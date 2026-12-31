using Nagwag.Devices.Contract.Kept;
using Nagwag.Packs.Watch.Photos.Failures;

namespace Nagwag.Packs.Watch.Photos.Streaming;

/// <summary>
/// Reads the photos the Eye takes every half second out of its queue as they come, in order and none twice, and asks
/// for the watch to go on for as long as it is wanted. It runs once at a time.
/// </summary>
/// <remarks>
/// Lease and cursor: the Eye stops by itself soon after nobody asks any more, and the queue stays the Eye's, so a lost
/// line costs nothing. The next one reads on after the last number that was taken in here.
/// </remarks>
/// <param name="source">Opens the line to the Eye, and numbers its photos.</param>
/// <param name="limits">How often it asks, and what it puts up with.</param>
/// <param name="clock">The steady time.</param>
internal sealed class EyePhotoStream(StreamSource source, StreamLimits limits, TimeProvider clock)
{
    /// <summary>The last number that was taken in, kept from one run to the next.</summary>
    private KeptNumber? _last;

    /// <summary>How many lines were lost since the last good read.</summary>
    private int _lost;

    /// <summary>Whether this run is past what was in the queue before it began.</summary>
    private bool _hasCaughtUp;

    /// <summary>When the queue was last read to its end, so what comes later was taken about then or after.</summary>
    private long _endSeenAt;

    /// <summary>
    /// Hands on each photo and each gap until it is stopped, or until the Eye doesn't give them, and then says why.
    /// What was in the queue before is passed over, since quiet may have been asked for in that time.
    /// </summary>
    /// <param name="check">
    /// What stands against asking the Eye, looked at before each ask. An Eye that can't be reached is tried again.
    /// </param>
    /// <param name="hear">Gets each of them in order. It must be quick, since the next read waits for it.</param>
    /// <param name="stop">Ends it at once, and nothing is handed on after that.</param>
    public async Task<StreamTrouble> RunAsync(Func<CancellationToken, Task<StreamTrouble?>> check,
        Action<StreamPart> hear, CancellationToken stop)
    {
        (_lost, _hasCaughtUp) = (0, false);
        while (true)
        {
            stop.ThrowIfCancellationRequested();
            try
            {
                return await FollowAsync(check, hear, stop).ConfigureAwait(false);
            }
            catch (Exception) when (!stop.IsCancellationRequested)
            {
                // Whatever broke, the queue is still the Eye's, and the next line reads on from the same number.
            }

            if (++_lost >= limits.MostLost) return StreamTrouble.EyeLost;

            await Task.Delay(limits.AgainAfter, clock, stop).ConfigureAwait(false);
        }
    }

    /// <summary>Reads over one line until the Eye says no. A line that is lost is a failure.</summary>
    private async Task<StreamTrouble> FollowAsync(Func<CancellationToken, Task<StreamTrouble?>> check,
        Action<StreamPart> hear, CancellationToken stop)
    {
        await using var line = await InTimeAsync(source.OpenAsync, stop).ConfigureAwait(false);
        var isAllowed = false;
        var since = clock.GetTimestamp();
        while (true)
        {
            // Asked again soon for as long as it isn't allowed, and now and then once it is.
            if (!isAllowed || clock.GetElapsedTime(since) >= limits.RenewEvery)
            {
                var askedAt = clock.GetTimestamp();
                if (await InTimeAsync(check, stop).ConfigureAwait(false) is { } against)
                    return against is StreamTrouble.EyeLost ? throw Lost() : against;

                var trouble = await InTimeAsync(line.AskAsync, stop).ConfigureAwait(false);
                var wasAllowed = isAllowed;
                isAllowed = trouble is null;
                if (isAllowed || wasAllowed) since = askedAt;
                if (trouble is { } why &&
                    (why is not StreamTrouble.NotAllowed || clock.GetElapsedTime(since) >= limits.AllowedWithin))
                    return why;
            }

            var isMoreWaiting = isAllowed && await TakeInAsync(line, hear, stop).ConfigureAwait(false);
            if (!isMoreWaiting) await Task.Delay(limits.ReadEvery, clock, stop).ConfigureAwait(false);
        }
    }

    /// <summary>Takes in one read of the queue. Whether more may be waiting right behind it.</summary>
    private async Task<bool> TakeInAsync(IWatchLine line, Action<StreamPart> hear, CancellationToken stop)
    {
        var began = clock.GetTimestamp();
        var before = _last;
        var group = await InTimeAsync(ending => line.ReadAsync(before, ending), stop).ConfigureAwait(false);
        if (before is not null && group.Start != before.Start)
        {
            // It was started again, or is another Eye. The next line looks which before anything of it is taken in.
            _last = null;
            throw Lost();
        }

        _lost = 0;
        _last = group.ReadUpTo ?? before;
        if (!_hasCaughtUp)
        {
            _hasCaughtUp = _last == before;
            _endSeenAt = began;
            return !_hasCaughtUp;
        }

        foreach (var part in group.Parts)
        {
            stop.ThrowIfCancellationRequested();
            hear(part.Photo is { } photo
                ? part with { Photo = photo with { CaptureSequence = source.NumberNext(), AskedAt = _endSeenAt } }
                : part);
        }

        if (group.Parts.Count > 1) return true;

        _endSeenAt = began;
        return false;
    }

    /// <summary>One word with the Eye, given up when it takes too long. After the stop nothing of it counts.</summary>
    private async Task<T> InTimeAsync<T>(Func<CancellationToken, Task<T>> ask, CancellationToken stop)
    {
        using var time = new CancellationTokenSource(limits.CallTime, clock);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(stop, time.Token);
        var answer = await ask(either.Token).ConfigureAwait(false);
        stop.ThrowIfCancellationRequested();
        return answer;
    }

    private static PhotoFailedException Lost() => new(PhotoFailure.EyeLost);
}
