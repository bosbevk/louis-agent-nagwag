using Nagwag.Devices.Contract.Kept;
using Nagwag.Packs.Watch.Photos.Streaming.Reading;

namespace Nagwag.Packs.Watch.Photos.Streaming.Following;

/// <summary>
/// Reads the Eye's queue, and begins close to a movement's first photo, since the older ones would only be thrown away
/// once they were here.
/// </summary>
/// <param name="limits">How often the Eye takes a photo, and how many more are read to be safe.</param>
/// <param name="calls">Gives up on a read that takes too long.</param>
/// <param name="tell">
/// Hears of each read, how long it took, and whether the camera was open when something moved. It must be quick and
/// never throw.
/// </param>
/// <param name="clock">The steady time.</param>
internal sealed class QueueReader(StreamLimits limits, TimedCalls calls, Action<KeptGroup, TimeSpan, bool> tell,
    TimeProvider clock)
{
    /// <summary>What comes after this number, or from the first the Eye holds.</summary>
    public Task<(KeptGroup Group, KeptNumber? After, long Began)> ReadOnAsync(IWatchLine line, KeptNumber? after,
        Progress progress, CancellationToken stop) =>
        ReadAsync(ending => line.ReadAsync(after, ending), after, progress, stop);

    /// <summary>
    /// The first read for what moved just now. What it leaves out after the last number was all taken before that.
    /// </summary>
    /// <param name="line">The line to the Eye.</param>
    /// <param name="last">The last number that was read.</param>
    /// <param name="progress">When it moved, and whether the camera was open then.</param>
    /// <param name="stop">Ends it at once.</param>
    public async Task<(KeptGroup Group, KeptNumber? After, long Began)> ReadFirstAsync(IWatchLine line,
        KeptNumber last, Progress progress, CancellationToken stop)
    {
        var end = await ReadAsync(ending => line.FindEndAsync(last.Start, ending), last, progress, stop)
            .ConfigureAwait(false);
        if (end.Group.Start != last.Start) return end;

        // The Eye may have taken more than it should, so each try is checked, and the next goes back further.
        var newest = end.Group.ReadUpTo?.Place ?? last.Place;
        var back = CountBack(progress, end.Began);
        while (newest - back > last.Place)
        {
            var from = new KeptNumber(last.Start, newest - back);
            var read = await ReadOnAsync(line, from, progress, stop).ConfigureAwait(false);
            if (read.Group.Start != last.Start || BeginsBefore(read.Group, progress.Since)) return read;

            // Missing photos tell no age, so behind them only a small step can't land far in the old ones.
            back += read.Group.Parts is [{ Photo: not null }, ..] ? back : Math.Min(back, limits.StepInAGap);
        }

        return await ReadOnAsync(line, last, progress, stop).ConfigureAwait(false);
    }

    /// <summary>
    /// How many numbers before the newest the first try begins. A closed camera gave none until the Eye was asked, so
    /// behind what came since are the last movement's photos.
    /// </summary>
    private long CountBack(Progress progress, long now) => progress is { WasOpenBefore: false, AllowedAt: { } at }
        ? (long)(clock.GetElapsedTime(at, now) / limits.ReadEvery) + 1
        : (long)Math.Ceiling(clock.GetElapsedTime(progress.Since) / limits.ReadEvery) + limits.MoreToBeSafe;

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
        Func<CancellationToken, Task<KeptGroup>> read, KeptNumber? after, Progress progress, CancellationToken stop)
    {
        var began = clock.GetTimestamp();
        var group = await calls.AskAsync(read, stop).ConfigureAwait(false);
        tell(group, clock.GetElapsedTime(began), progress.WasOpenBefore);
        return (group, after, began);
    }
}
