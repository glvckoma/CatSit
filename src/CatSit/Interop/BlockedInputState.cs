namespace CatSit.Interop;

public sealed class BlockedInputState<T> where T : struct
{
    private readonly HashSet<T> _passed = [];
    private readonly HashSet<T> _swallowed = [];
    private HashSet<T> _suspects = [];

    public IReadOnlyList<T> ReleaseStale(Func<T, bool> isStillDown)
    {
        var up = _passed.Where(input => !isStillDown(input)).ToHashSet();
        var stale = up.Where(_suspects.Contains).ToArray();
        _passed.ExceptWith(stale);
        _suspects = up;
        return stale;
    }

    public bool ShouldSwallow(T input, bool isDown, bool blocking)
    {
        _suspects.Remove(input);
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
