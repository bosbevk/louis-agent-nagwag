namespace Nagwag.Packs.Watch.Movements.Waking.Following.Due;

/// <summary>
/// Counts the looks by themselves in a row that showed nobody and nothing new, as with a sensor that is stuck on, and
/// says how long the next one pauses first. The waking's one loop alone uses it.
/// </summary>
/// <param name="limits">The longest pause there may be.</param>
internal sealed class EmptyLooks(WakeLimits limits)
{
    /// <summary>How many of them there are before the first pause.</summary>
    private const int BeforeAPause = 3;

    /// <summary>The pauses before the longest one.</summary>
    private static IReadOnlyList<TimeSpan> Shorter { get; } = [TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5)];

    private int _inARow;

    /// <summary>How long the next look by itself pauses; none before there were enough of them.</summary>
    public TimeSpan Pause
    {
        get
        {
            var step = _inARow - BeforeAPause;
            if (step < 0) return TimeSpan.Zero;

            return step < Shorter.Count && Shorter[step] < limits.LongestPause ? Shorter[step] : limits.LongestPause;
        }
    }

    /// <summary>One more look by itself showed nothing.</summary>
    public void Note() => _inARow = Math.Min(_inARow + 1, BeforeAPause + Shorter.Count);

    /// <summary>Something moved, was seen or went wrong, so the next look waits for nothing.</summary>
    public void Forget() => _inARow = 0;
}
