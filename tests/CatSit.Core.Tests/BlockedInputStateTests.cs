using CatSit.Core.Detection;
using CatSit.Interop;

namespace CatSit.Core.Tests;

public class BlockedInputStateTests
{
    private const int Ctrl = 0xA2;

    [Fact]
    public void BlockedDownAndMatchingUp_AreBothSwallowedAfterUnlock()
    {
        var state = new BlockedInputState<MouseButton>();
        Assert.True(state.ShouldSwallow(MouseButton.Left, isDown: true, blocking: true));
        Assert.True(state.ShouldSwallow(MouseButton.Left, isDown: false, blocking: false));
        Assert.False(state.ShouldSwallow(MouseButton.Left, isDown: false, blocking: false));
    }

    [Fact]
    public void UnblockedDownAndUp_AreNotSwallowed()
    {
        var state = new BlockedInputState<int>();
        Assert.False(state.ShouldSwallow(Ctrl, isDown: true, blocking: false));
        Assert.False(state.ShouldSwallow(Ctrl, isDown: false, blocking: false));
    }

    [Fact]
    public void KeyHeldWhenLockEngages_StillReleases()
    {
        var state = new BlockedInputState<int>();
        Assert.False(state.ShouldSwallow(Ctrl, isDown: true, blocking: false));
        Assert.True(state.ShouldSwallow(Ctrl, isDown: true, blocking: true));
        Assert.False(state.ShouldSwallow(Ctrl, isDown: false, blocking: true));
    }

    [Fact]
    public void ReleaseWithoutSeenPress_PassesWhileBlocking()
    {
        var state = new BlockedInputState<int>();
        Assert.False(state.ShouldSwallow(Ctrl, isDown: false, blocking: true));
    }

    [Fact]
    public void BlockedKeyRepeatingAfterUnlock_PassesItsRelease()
    {
        var state = new BlockedInputState<int>();
        Assert.True(state.ShouldSwallow(Ctrl, isDown: true, blocking: true));
        Assert.False(state.ShouldSwallow(Ctrl, isDown: true, blocking: false));
        Assert.False(state.ShouldSwallow(Ctrl, isDown: false, blocking: false));
    }

    [Fact]
    public void MissedRelease_IsReportedOnlyAfterTwoChecks()
    {
        var state = new BlockedInputState<int>();
        state.ShouldSwallow(Ctrl, isDown: true, blocking: false);
        Assert.Empty(state.ReleaseStale(_ => false));
        Assert.Equal([Ctrl], state.ReleaseStale(_ => false));
        Assert.Empty(state.ReleaseStale(_ => false));
    }

    [Fact]
    public void KeyStillDown_IsNotReleased()
    {
        var state = new BlockedInputState<int>();
        state.ShouldSwallow(Ctrl, isDown: true, blocking: false);
        Assert.Empty(state.ReleaseStale(_ => true));
        Assert.Empty(state.ReleaseStale(_ => true));
    }

    [Fact]
    public void PressBetweenChecks_RestartsTheStaleCount()
    {
        var state = new BlockedInputState<int>();
        state.ShouldSwallow(Ctrl, isDown: true, blocking: false);
        state.ReleaseStale(_ => false);
        state.ShouldSwallow(Ctrl, isDown: true, blocking: false);
        Assert.Empty(state.ReleaseStale(_ => false));
    }

    [Fact]
    public void Inputs_AreTrackedIndependently()
    {
        var state = new BlockedInputState<MouseButton>();
        Assert.False(state.ShouldSwallow(MouseButton.Left, isDown: true, blocking: false));
        Assert.True(state.ShouldSwallow(MouseButton.Right, isDown: true, blocking: true));
        Assert.False(state.ShouldSwallow(MouseButton.Left, isDown: false, blocking: true));
        Assert.True(state.ShouldSwallow(MouseButton.Right, isDown: false, blocking: true));
    }
}
