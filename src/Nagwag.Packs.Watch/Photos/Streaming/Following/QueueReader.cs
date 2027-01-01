using Nagwag.Devices.Contract.Kept;
using Nagwag.Packs.Watch.Photos.Streaming.Reading;

namespace Nagwag.Packs.Watch.Photos.Streaming.Following;

/// <summary>
/// Reads the Eye's queue, and begins close to a movement's first photo, since the older ones would only be thrown away
/// once they were here.
/// </summary>
/// <param name="limits">How often the Eye takes a photo, and how many more are read to be safe.</param>
/// <param name="calls">Gives up on a read that takes too long.</param>
/// <param name="tell">Hears of each read, and how long it took. It must be quick and never throw.</param>
/// <param name="clock">The steady time.</param>
internal sealed class QueueReader(StreamLimits limits, TimedCalls calls, Action<KeptGroup, TimeSpan> tell,
    TimeProvider clock)
{
    /// <summary>What comes after this number, or from the first the Eye holds.</summary>
    public Task<(KeptGroup Group, KeptNumber? After, long Began)> ReadOnAsync(IWatchLine line, KeptNumber? after,
        CancellationToken stop) => ReadAsync(ending => line.ReadAsync(after, ending), after, stop);

    /// <summary>
    /// The first read for what moved at this moment. What it leaves out after the last number was all taken before.
    /// </summary>
    /// <param name="line">The line to the Eye.</param>
    /// <param name="last">The last number that was read.</param>
    /// <param name="since">When it moved, on the steady clock.</param>
    /// <param name="stop">Ends it at once.</param>
    public async Task<(KeptGroup Group, KeptNumber? After, long Began)> ReadFirstAsync(IWatchLine line,
        KeptNumber last, long since, CancellationToken stop)
    {
        var end = await ReadAsync(ending => line.FindEndAsync(last.Start, ending), last, stop).ConfigureAwait(false);
        if (end.Group.Start != last.Start) return end;

        // The Eye may have taken them faster than it should, so each try is checked, and the next goes back further.
        var newest = end.Group.ReadUpTo?.Place ?? last.Place;
        var back = (long)Math.Ceiling(clock.GetElapsedTime(since) / limits.ReadEvery) + limits.MoreToBeSafe;
        for (; newest - back > last.Place; back *= 2)
        {
            var from = new KeptNumber(last.Start, newest - back);
            var read = await ReadOnAsync(line, from, stop).ConfigureAwait(false);
            if (read.Group.Start != last.Start || BeginsBefore(read.Group, since)) return read;
        }

        return await ReadOnAsync(line, last, stop).ConfigureAwait(false);
    }

    /// <summary>
    /// Whether its first photo was surely taken before this moment, and so each one with a lower number too.
    /// </summary>
    private bool BeginsBefore(KeptGroup group, long since)
    {
        if (group.Parts.FirstOrDefault(part => part.Photo is not null) is not { } first) return false;

        // It can be no newer than if the Eye had told its age just now.
        return clock.GetElapsedTime(since) < first.Age;
    }

    /// <summary>One read, and when it began.</summary>
    private async Task<(KeptGroup Group, KeptNumber? After, long Began)> ReadAsync(
        Func<CancellationToken, Task<KeptGroup>> read, KeptNumber? after, CancellationToken stop)
    {
        var began = clock.GetTimestamp();
        var group = await calls.AskAsync(read, stop).ConfigureAwait(false);
        tell(group, clock.GetElapsedTime(began));
        return (group, after, began);
    }
}
