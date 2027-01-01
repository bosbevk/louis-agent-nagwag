using Nagwag.Devices.Contract.Kept;
using Nagwag.Packs.Watch.Photos.Failures;
using Nagwag.Packs.Watch.Photos.Losing;
using Nagwag.Packs.Watch.Photos.Streaming.Reading;

namespace Nagwag.Packs.Watch.Photos.Streaming.Following;

/// <summary>
/// Reads the photos the Eye takes every half second out of its queue as they come, in order and none twice, and asks
/// for the watch to go on for as long as it is wanted. It runs once at a time.
/// </summary>
/// <remarks>
/// Lease and cursor: the Eye stops by itself soon after nobody asks any more, and the queue stays the Eye's, so a lost
/// line costs nothing. The next one reads on after the last number that was handed on here.
/// </remarks>
/// <param name="source">Opens the line to the Eye, and numbers its photos.</param>
/// <param name="limits">How often it asks, and what it puts up with.</param>
/// <param name="tell">
/// Hears of each read of the queue, how long it took, and whether the camera was open when something moved. It must be
/// quick and never throw.
/// </param>
/// <param name="clock">The steady time.</param>
internal sealed class EyePhotoStream(StreamSource source, StreamLimits limits, Action<KeptGroup, TimeSpan, bool> tell,
    TimeProvider clock)
{
    private readonly OpenWatch _open = new(source, limits, clock);
    private readonly TimedCalls _calls = new(limits, clock);
    private readonly QueueReader _reader = new(limits, new TimedCalls(limits, clock), tell, clock);

    /// <summary>The start of the Eye that was read last, and the last number handed on, kept between runs.</summary>
    private (StartName? Start, KeptNumber? Last) _cursor;

    /// <summary>The run that broke off before the queue was empty, and when it began; none after a whole one.</summary>
    private (long Since, int QuietChanges)? _brokenOff;

    /// <summary>
    /// Something moves, though no run may have begun for it yet. A camera that is still open from the last one goes on,
    /// and the next run has its photos from now on. It never throws and opens no closed camera.
    /// </summary>
    /// <param name="mayAsk">Whether the Eye may be asked now.</param>
    /// <param name="quietChanges">How often quiet was asked for or lifted by now.</param>
    /// <param name="stops">What ends it at once.</param>
    public Task GoOnAsync(Func<CancellationToken, Task<bool>> mayAsk, int quietChanges,
        params CancellationToken[] stops) => _open.GoOnAsync(mayAsk, quietChanges, stops);

    /// <summary>
    /// A run is likely to begin soon. Has the Eye open a closed camera for it now, so that the run finds photos there.
    /// It never throws, and a run asks for itself whatever came of this.
    /// </summary>
    /// <param name="quietChanges">How often quiet was asked for or lifted by now.</param>
    /// <param name="stops">What ends it at once.</param>
    public Task AskAheadAsync(int quietChanges, params CancellationToken[] stops) =>
        _open.AskAheadAsync(quietChanges, stops);

    /// <summary>
    /// Hands on each photo and each gap until no more are wanted or the Eye doesn't give them, and then what the queue
    /// still has. Why the Eye gives no more, or none when no more were wanted.
    /// </summary>
    /// <param name="run">What it goes by. Photos from before it are passed over, as it may have been quiet.</param>
    /// <param name="enough">No more photos are wanted than the Eye has taken by then.</param>
    /// <param name="stop">Ends it at once, and nothing is handed on after that.</param>
    public async Task<StreamTrouble?> RunAsync(StreamRun run, CancellationToken enough, CancellationToken stop)
    {
        // One that the Eye or a fault broke off left photos behind that belong to the same watch.
        var isGoingOn = _brokenOff is { } before && before.QuietChanges == run.QuietChanges;
        var since = isGoingOn ? Math.Min(_brokenOff!.Value.Since, run.Since) : run.Since;
        if (_open.TakeSince(run.QuietChanges) is { } wentOnSince) since = Math.Min(since, wentOnSince);
        _brokenOff = (since, run.QuietChanges);
        var now = clock.GetTimestamp();
        var progress = new Progress
        {
            Since = since,
            WasOpenBefore = _open.WasOpenAt(since),
            AllowedAt = _open.TakeAhead(run.QuietChanges),
            IsPastTheOld = isGoingOn,
            WasOpen = isGoingOn,
            HeardAt = now
        };
        while (true)
        {
            stop.ThrowIfCancellationRequested();
            try
            {
                var trouble = await FollowAsync(run, progress, enough, stop).ConfigureAwait(false);
                _brokenOff = null;
                return trouble;
            }
            catch (OlderEyeException)
            {
                // Each further ask would keep its camera open for photos nobody can read.
                _brokenOff = null;
                return StreamTrouble.OlderEye;
            }
            catch (Exception) when (!stop.IsCancellationRequested)
            {
                // Whatever broke, the queue is still the Eye's, and the next line reads on from the same number.
            }

            if (++progress.Lost >= limits.MostLost)
            {
                // An Eye that never began for this watch left nothing behind to go on with.
                if (progress.WasOpen) run.MayMiss(LossCause.Network);
                else _brokenOff = null;
                return StreamTrouble.EyeLost;
            }

            await Task.Delay(limits.AgainAfter, clock, stop).ConfigureAwait(false);
        }
    }

    /// <summary>Reads over one line until the queue is empty after the end. A line that is lost is a failure.</summary>
    private async Task<StreamTrouble?> FollowAsync(StreamRun run, Progress progress, CancellationToken enough,
        CancellationToken stop)
    {
        await using var line = await _calls.AskAsync(source.OpenAsync, stop).ConfigureAwait(false);
        // Behind another line may be another Eye, so it is looked at before anything is asked or read.
        if (await CheckAsync(run, stop).ConfigureAwait(false) is { } against)
        {
            if (against is StreamTrouble.AnotherEye || !progress.WasOpen) return against;

            progress.End(against, clock);
        }

        var isAllowed = false;
        var hasLooked = true;
        var since = clock.GetTimestamp();
        while (true)
        {
            if (enough.IsCancellationRequested) progress.End(null, clock);
            // Asked again soon for as long as it isn't allowed, and now and then once it is.
            if (progress.EndedAt is null && (!isAllowed || clock.GetElapsedTime(since) >= limits.RenewEvery))
            {
                var askedAt = clock.GetTimestamp();
                var trouble = hasLooked ? null : await CheckAsync(run, stop).ConfigureAwait(false);
                hasLooked = false;
                if (trouble is StreamTrouble.AnotherEye) return trouble;

                var mayWait = trouble is null;
                if (mayWait)
                {
                    trouble = await _calls.AskAsync(line.AskAsync, stop).ConfigureAwait(false);
                    _open.NoteAnswer(askedAt, isAllowed: trouble is null);
                }

                var wasAllowed = isAllowed;
                isAllowed = trouble is null;
                progress.WasOpen |= isAllowed;
                if (isAllowed) progress.AllowedAt ??= clock.GetTimestamp();
                if (isAllowed || wasAllowed) since = askedAt;
                mayWait &= trouble is StreamTrouble.NotAllowed && clock.GetElapsedTime(since) < limits.AllowedWithin;
                if (trouble is { } why && !mayWait)
                {
                    // An Eye that never opened its camera for this has nothing of it in the queue.
                    if (why is StreamTrouble.NotOffered || !progress.WasOpen) return why;

                    progress.End(why, clock);
                }
            }

            var isMoreWaiting = progress.WasOpen &&
                                await TakeInAsync(line, run, progress, stop).ConfigureAwait(false);
            if (isMoreWaiting) continue;
            if (progress.IsOver(limits.EmptyAfter, clock)) return progress.Why;

            await Task.Delay(limits.ReadEvery, clock, stop).ConfigureAwait(false);
        }
    }

    /// <summary>What stands against asking the Eye. That it can't be reached is a lost line.</summary>
    private async Task<StreamTrouble?> CheckAsync(StreamRun run, CancellationToken stop) =>
        await _calls.AskAsync(run.CheckAsync, stop).ConfigureAwait(false) is { } against
            ? against is StreamTrouble.EyeLost ? throw Lost() : against
            : null;

    /// <summary>Takes in one read of the queue. Whether more may be waiting right behind it.</summary>
    private async Task<bool> TakeInAsync(IWatchLine line, StreamRun run, Progress progress, CancellationToken stop)
    {
        var last = _cursor.Last;
        var isFirst = last is not null && progress is { IsPastTheOld: false, HasLeftOutTheOld: false };
        var (group, before, began) = isFirst
            ? await _reader.ReadFirstAsync(line, last!, progress, stop).ConfigureAwait(false)
            : await _reader.ReadOnAsync(line, last, progress, stop).ConfigureAwait(false);
        if (_cursor.Start is { } start && group.Start != start)
        {
            // It was started again, or is another Eye. The next line looks which before anything of it is taken in.
            _cursor = default;
            progress.IsStartedAgain = progress.HasRead;
            throw Lost();
        }

        _cursor.Start = group.Start;
        var isStartedAgain = progress.NoteGoodRead(began, clock);
        if (isStartedAgain) run.MayMiss(LossCause.EyeRestarted);
        if (isFirst)
        {
            // Those in between are all from before this began, and were left at the Eye.
            if (before!.Place > last!.Place) run.PassOver(before.Place - last.Place);
            (progress.HasLeftOutTheOld, _cursor.Last) = (true, before);
        }

        foreach (var part in group.Parts)
        {
            stop.ThrowIfCancellationRequested();
            // The photo is no newer than this, however long the read was on its way.
            var takenAt = began - (long)(part.Age.TotalSeconds * clock.TimestampFrequency);
            if (part.Photo is not null && takenAt > progress.EndedAt)
            {
                progress.IsEmpty = true;
                return false;
            }

            if (part.Photo is not null ? takenAt < progress.Since : !progress.IsPastTheOld)
            {
                run.PassOver(Math.Max(part.Missing, 1));
            }
            else
            {
                (progress.IsPastTheOld, progress.HeardAt) = (true, clock.GetTimestamp());
                await run.HearAsync(part.Photo is { } photo
                    ? part with { Photo = Number(photo, takenAt) }
                    : part with { Away = progress.Away }).ConfigureAwait(false);
            }

            // Only now, so one that wasn't taken in to the end is read again.
            _cursor.Last = part.Last;
        }

        _cursor.Last = group.ReadUpTo ?? before;
        if (group.Parts.Count > 1) return true;

        // What comes after an empty read is new, whatever its reason.
        if (group.Parts.Count == 0) (progress.IsPastTheOld, progress.Away) = (true, TimeSpan.Zero);
        return false;
    }

    /// <summary>The photo with its place among all asks. It counts as asked for when it was taken.</summary>
    private EyePhoto Number(EyePhoto photo, long takenAt) => photo with
    {
        CaptureSequence = source.NumberNext(),
        AskedAt = takenAt,
        CameAt = clock.GetTimestamp()
    };

    private static PhotoFailedException Lost() => new(PhotoFailure.EyeLost);
}
