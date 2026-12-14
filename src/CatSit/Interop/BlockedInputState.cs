namespace CatSit.Interop;

public sealed class BlockedInputState<T> where T : struct
{
    private readonly HashSet<T> _passed = [];
    private readonly HashSet<T> _swallowed = [];

    public bool ShouldSwallow(T input, bool isDown, bool blocking)
    {
        if (!isDown)
        {
            var wasSwallowed = _swallowed.Remove(input);
            return !_passed.Remove(input) && wasSwallowed;
        }

        if (blocking)
        {
            if (!_passed.Contains(input)) _swallowed.Add(input);
            return true;
        }

        _swallowed.Remove(input);
        _passed.Add(input);
        return false;
    }
}
