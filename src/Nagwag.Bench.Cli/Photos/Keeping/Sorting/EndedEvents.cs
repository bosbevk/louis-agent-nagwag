namespace Nagwag.Bench.Cli.Photos.Keeping.Sorting;

/// <summary>
/// Knows which events are over: those to which nothing was added for a while, not by a late look either. One to which
/// something comes after all is over again later.
/// </summary>
/// <param name="clock">The steady time.</param>
internal sealed class EndedEvents(TimeProvider clock)
{
    /// <summary>How long nothing may be added before an event counts as over.</summary>
    public static readonly TimeSpan OverAfter = TimeSpan.FromMinutes(1);

    private readonly Dictionary<string, long> _changedAt = [];

    /// <summary>Something was added to the event in this folder.</summary>
    public void NoteChange(string folder) => _changedAt[folder] = clock.GetTimestamp();

    /// <summary>Takes out the folders of the events that are over, or of all when the program ends.</summary>
    public IReadOnlyList<string> Take(bool isTheEnd)
    {
        List<string> over =
        [
            .. _changedAt.Where(one => isTheEnd || clock.GetElapsedTime(one.Value) >= OverAfter).Select(one => one.Key)
        ];
        foreach (var folder in over) _changedAt.Remove(folder);
        return over;
    }
}
