namespace Nagwag.Devices.Drivers.Camera.Feed;

/// <summary>
/// Whose turn it is at a camera that isn't open: a single still's while one runs, and before any new one that of
/// whoever waits to open it. Whoever holds it reads and changes it only under that owner's lock.
/// </summary>
internal sealed class StillTurn
{
    private TaskCompletionSource? _still;
    private int _openers;

    /// <summary>Whether a new single still may begin, as far as stills and openings go.</summary>
    public bool IsFree => _still is null && _openers == 0;

    /// <summary>Done once the still under way is over, or none when no still runs.</summary>
    public Task? StillEnded => _still?.Task;

    /// <summary>Gives a single still its turn, until it is over.</summary>
    public void BeginStill() => _still = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Ends the still's turn, and tells whoever waits for that.</summary>
    public void EndStill()
    {
        _still?.SetResult();
        _still = null;
    }

    /// <summary>Counts one more proof or opening as its call begins, or one less as that call ends.</summary>
    public void CountOpeners(int change) => _openers += change;
}
