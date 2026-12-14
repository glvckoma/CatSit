using System.Runtime.InteropServices;
using System.Windows.Threading;
using CatSit.Core.Detection;
using CatSit.Core.Hotkeys;
using CatSit.Core.Settings;

namespace CatSit.Interop;

public sealed class InputHookManager : IDisposable
{
    private const int StaleKeyPollMs = 200;

    private readonly HookThread _hookThread = new();
    private readonly BlockedInputState<int> _keys = new();
    private readonly BlockedInputState<MouseButton> _mouseButtons = new();
    private readonly Dispatcher _appDispatcher;
    private NativeMethods.HookProc? _keyboardProc;
    private NativeMethods.HookProc? _mouseProc;
    private IntPtr _keyboardHook;
    private IntPtr _mouseHook;
    private DispatcherTimer? _staleKeyTimer;
    private volatile bool _blockKeyboard;
    private volatile bool _blockMouse;
    private volatile bool _hotkeyLocksKeyboard;
    private volatile bool _hotkeyLocksMouse;
    private volatile bool _allowMouseMovementWhileBlocked;
    private volatile HotkeyCombo? _toggleHotkey;
    private bool _hotkeyTriggerDown;
    private bool _started;
    private int _modifierState;

    public InputHookManager(Dispatcher appDispatcher)
    {
        _appDispatcher = appDispatcher;
    }

    public event Action<KeyEventInfo>? KeyEvent;
    public event Action<MouseEventInfo>? MouseEvent;
    public event Action<int, int>? BlockedLeftClick;
    public event Action<bool>? HotkeyToggled;

    public bool BlockKeyboard
    {
        get => _blockKeyboard;
        set => _blockKeyboard = value;
    }

    public bool BlockMouse
    {
        get => _blockMouse;
        set => _blockMouse = value;
    }

    public bool HotkeyLocksKeyboard
    {
        get => _hotkeyLocksKeyboard;
        set => _hotkeyLocksKeyboard = value;
    }

    public bool HotkeyLocksMouse
    {
        get => _hotkeyLocksMouse;
        set => _hotkeyLocksMouse = value;
    }

    public bool AllowMouseMovementWhileBlocked
    {
        get => _allowMouseMovementWhileBlocked;
        set => _allowMouseMovementWhileBlocked = value;
    }

    public HotkeyCombo? ToggleHotkey
    {
        get => _toggleHotkey;
        set => _toggleHotkey = value;
    }

    public void Start()
    {
        _hookThread.Start();
        _hookThread.Dispatcher.Invoke(() =>
        {
            _keyboardProc = KeyboardCallback;
            _mouseProc = MouseCallback;
            var module = NativeMethods.GetModuleHandleW(null);
            _keyboardHook = NativeMethods.SetWindowsHookExW(NativeMethods.WH_KEYBOARD_LL, _keyboardProc, module, 0);
            _mouseHook = NativeMethods.SetWindowsHookExW(NativeMethods.WH_MOUSE_LL, _mouseProc, module, 0);
            _staleKeyTimer = new DispatcherTimer(
                TimeSpan.FromMilliseconds(StaleKeyPollMs),
                DispatcherPriority.Normal,
                (_, _) => ReleaseStaleKeys(),
                Dispatcher.CurrentDispatcher);
        });
        if (_keyboardHook == IntPtr.Zero || _mouseHook == IntPtr.Zero)
        {
            throw new InvalidOperationException("Failed to install input hooks");
        }
        _started = true;
    }

    public void Dispose()
    {
        if (!_started) return;
        _started = false;
        _hookThread.Dispatcher.Invoke(() =>
        {
            _staleKeyTimer?.Stop();
            if (_keyboardHook != IntPtr.Zero) NativeMethods.UnhookWindowsHookEx(_keyboardHook);
            if (_mouseHook != IntPtr.Zero) NativeMethods.UnhookWindowsHookEx(_mouseHook);
            _keyboardHook = IntPtr.Zero;
            _mouseHook = IntPtr.Zero;
        });
        _hookThread.Stop();
    }

    private IntPtr KeyboardCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode < 0) return NativeMethods.CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
        var msg = wParam.ToInt32();
        var isDown = msg is NativeMethods.WM_KEYDOWN or NativeMethods.WM_SYSKEYDOWN;
        var isUp = msg is NativeMethods.WM_KEYUP or NativeMethods.WM_SYSKEYUP;
        if (!isDown && !isUp) return NativeMethods.CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
        var data = Marshal.PtrToStructure<NativeMethods.KBDLLHOOKSTRUCT>(lParam);
        var vk = (int)data.vkCode;
        var injected = (data.flags & NativeMethods.LLKHF_INJECTED) != 0;
        if (!injected) _modifierState = ModifierTracker.Update(_modifierState, vk, isDown);
        var hotkey = _toggleHotkey;
        if (hotkey is not null && !injected && vk == hotkey.Vk)
        {
            if (!isDown)
            {
                _hotkeyTriggerDown = false;
            }
            else if (_hotkeyTriggerDown)
            {
                return (IntPtr)1;
            }
            else if (HotkeyMatcher.Matches(hotkey, _modifierState, vk))
            {
                _hotkeyTriggerDown = true;
                _keys.ShouldSwallow(vk, isDown: true, blocking: true);
                var nowLocked = ToggleLockOnHookThread();
                var toggled = HotkeyToggled;
                if (toggled is not null) _appDispatcher.BeginInvoke(toggled, nowLocked);
                return (IntPtr)1;
            }
        }
        PublishKey(vk, isDown, injected);
        if ((!injected || IsMediaKey(vk)) && _keys.ShouldSwallow(vk, isDown, _blockKeyboard)) return (IntPtr)1;
        return NativeMethods.CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
    }

    private static bool IsMediaKey(int vk) => vk is >= NativeMethods.VK_VOLUME_MUTE and <= NativeMethods.VK_MEDIA_PLAY_PAUSE;

    private void ReleaseStaleKeys()
    {
        foreach (var vk in _keys.ReleaseStale(key => NativeMethods.GetAsyncKeyState(key) < 0))
        {
            _modifierState = ModifierTracker.Update(_modifierState, vk, isDown: false);
            PublishKey(vk, isDown: false, injected: false);
        }
    }

    private void PublishKey(int vk, bool isDown, bool injected)
    {
        var handler = KeyEvent;
        if (handler is null) return;
        var info = new KeyEventInfo(vk, isDown, Environment.TickCount64, injected, ModifierTracker.CtrlOrAltHeld(_modifierState));
        _appDispatcher.BeginInvoke(handler, info);
    }

    private bool ToggleLockOnHookThread()
    {
        if (_blockKeyboard || _blockMouse)
        {
            _blockKeyboard = false;
            _blockMouse = false;
            return false;
        }
        _blockKeyboard = _hotkeyLocksKeyboard;
        _blockMouse = _hotkeyLocksMouse;
        return _blockKeyboard || _blockMouse;
    }

    private IntPtr MouseCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode < 0) return NativeMethods.CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
        var data = Marshal.PtrToStructure<NativeMethods.MSLLHOOKSTRUCT>(lParam);
        var injected = (data.flags & NativeMethods.LLMHF_INJECTED) != 0;
        var msg = wParam.ToInt32();
        MouseButton? button = msg switch
        {
            NativeMethods.WM_LBUTTONDOWN or NativeMethods.WM_LBUTTONUP => MouseButton.Left,
            NativeMethods.WM_RBUTTONDOWN or NativeMethods.WM_RBUTTONUP => MouseButton.Right,
            NativeMethods.WM_MBUTTONDOWN or NativeMethods.WM_MBUTTONUP => MouseButton.Middle,
            NativeMethods.WM_XBUTTONDOWN or NativeMethods.WM_XBUTTONUP => MouseButton.X,
            _ => null
        };
        if (button is not null)
        {
            var isDown = msg is NativeMethods.WM_LBUTTONDOWN or NativeMethods.WM_RBUTTONDOWN
                or NativeMethods.WM_MBUTTONDOWN or NativeMethods.WM_XBUTTONDOWN;
            var blocking = _blockMouse && !injected;
            var swallow = !injected && _mouseButtons.ShouldSwallow(button.Value, isDown, _blockMouse);
            var handler = MouseEvent;
            if (handler is not null)
            {
                var info = new MouseEventInfo(button.Value, isDown, Environment.TickCount64, injected);
                _appDispatcher.BeginInvoke(handler, info);
            }
            if (blocking)
            {
                if (isDown && button == MouseButton.Left)
                {
                    var blockedClick = BlockedLeftClick;
                    if (blockedClick is not null) _appDispatcher.BeginInvoke(blockedClick, data.pt.X, data.pt.Y);
                }
            }
            return swallow ? (IntPtr)1 : NativeMethods.CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
        }
        if (_blockMouse && !injected
            && (msg != NativeMethods.WM_MOUSEMOVE || !_allowMouseMovementWhileBlocked)) return (IntPtr)1;
        return NativeMethods.CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
    }
}
