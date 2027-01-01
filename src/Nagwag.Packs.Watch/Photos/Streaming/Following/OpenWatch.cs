namespace Nagwag.Packs.Watch.Photos.Streaming.Following;

/// <summary>
/// Knows how long the Eye's camera stays open by the last ask, and asks for it to go on when something moves before it
/// has closed. Once it closes, the Eye leaves it alone for some seconds, and whoever passes then has no such photos.
/// </summary>
/// <remarks>
/// A sign only ever lengthens what is open. A closed camera is opened ahead of a run alone, and whether a sensor
/// notices something is the caller's to know.
/// </remarks>
/// <param name="source">Opens the line to the Eye.</param>
/// <param name="limits">How often it asks, and how long the Eye holds on after an ask.</param>
/// <param name="clock">The steady time.</param>
internal sealed class OpenWatch(StreamSource source, StreamLimits limits, TimeProvider clock)
{
    private readonly Lock _gate = new();

    /// <summary>When the last ask went out that the Eye said yes to; none once it said no.</summary>
    private long? _allowedAt;

    /// <summary>Since when it goes on for a movement that no run has taken up yet; none while it doesn't.</summary>
    private (long Since, int QuietChanges)? _goesOn;

    /// <summary>When the Eye was asked to open its camera for a run that hasn't begun; none when it wasn't.</summary>
    private (long At, int QuietChanges)? _ahead;

    private bool _isAsking;

    /// <summary>The Eye answered an ask that went out at this moment.</summary>
    public void NoteAnswer(long askedAt, bool isAllowed)
    {
        lock (_gate) _allowedAt = isAllowed ? askedAt : null;
    }

    /// <summary>Whether the last ask still held the camera open at this moment.</summary>
    public bool WasOpenAt(long moment)
    {
        lock (_gate) return _allowedAt is { } at && clock.GetElapsedTime(at, moment) < limits.HoldsFor;
    }

    /// <summary>
    /// Since when photos were asked for before a run began, for that run to take in. None when none were, when the
    /// camera has closed since, or when quiet came in between.
    /// </summary>
    public long? TakeSince(int quietChanges)
    {
        lock (_gate)
        {
            var goesOn = _goesOn;
            _goesOn = null;
            return goesOn is { } on && on.QuietChanges == quietChanges && IsOpen() ? on.Since : null;
        }
    }

    /// <summary>
    /// Something moves now. Asks for an open camera to go on when nobody did for a while. It never throws, and what
    /// fails is made good by the next sign.
    /// </summary>
    /// <param name="mayAsk">Whether the Eye may be asked now.</param>
    /// <param name="quietChanges">How often quiet was asked for or lifted by now.</param>
    /// <param name="stops">What ends it at once.</param>
    public async Task GoOnAsync(Func<CancellationToken, Task<bool>> mayAsk, int quietChanges,
        CancellationToken[] stops)
    {
        var movedAt = clock.GetTimestamp();
        if (!TryBegin()) return;

        try
        {
            using var time = new CancellationTokenSource(limits.CallTime, clock);
            using var either = CancellationTokenSource.CreateLinkedTokenSource([.. stops, time.Token]);
            await using var line = await source.OpenAsync(either.Token).ConfigureAwait(false);
            if (!await mayAsk(either.Token).ConfigureAwait(false)) return;

            // Later than the sign, so how long it holds is never thought longer than it is.
            var askedAt = clock.GetTimestamp();
            var isAllowed = await line.AskAsync(either.Token).ConfigureAwait(false) is null;
            TakeAnswer(movedAt, askedAt, isAllowed, quietChanges);
        }
        catch (Exception)
        {
            // The line is lost or it was stopped. The camera closes by itself unless the next sign's ask gets there.
        }
        finally
        {
            End();
        }
    }

    /// <summary>
    /// Has the Eye open its closed camera for a run that is likely to begin. Once is enough: the Eye's first answer is
    /// always no, and it opens by itself right after it. It never throws.
    /// </summary>
    /// <param name="quietChanges">How often quiet was asked for or lifted by now.</param>
    /// <param name="stops">What ends it at once.</param>
    public async Task AskAheadAsync(int quietChanges, CancellationToken[] stops)
    {
        if (!TryBeginAhead()) return;

        try
        {
            using var time = new CancellationTokenSource(limits.CallTime, clock);
            using var either = CancellationTokenSource.CreateLinkedTokenSource([.. stops, time.Token]);
            // No look at the Eye's health here: the photo that is on its way had one a moment ago, and the run has its
            // own before it reads anything.
            await using var line = await source.OpenAsync(either.Token).ConfigureAwait(false);
            NoteAhead(quietChanges);
            await line.AskAsync(either.Token).ConfigureAwait(false);
        }
        catch (Exception)
        {
            // The line is lost or it was stopped. The run asks for itself.
        }
        finally
        {
            End();
        }
    }

    /// <summary>
    /// When the Eye was asked ahead of a run, for that run to know since when there may be photos. None when it wasn't,
    /// when that no longer holds, or when quiet came in between.
    /// </summary>
    public long? TakeAhead(int quietChanges)
    {
        lock (_gate)
        {
            var ahead = _ahead;
            _ahead = null;
            return ahead is { } asked && asked.QuietChanges == quietChanges &&
                   clock.GetElapsedTime(asked.At) < limits.HoldsFor
                ? asked.At
                : null;
        }
    }

    /// <summary>Whether the camera is closed and nobody asks yet, and then the ask runs until its end.</summary>
    private bool TryBeginAhead()
    {
        lock (_gate)
        {
            if (_isAsking || IsOpen()) return false;

            return _isAsking = true;
        }
    }

    /// <summary>The Eye is asked now, for a run that began with quiet as it is.</summary>
    private void NoteAhead(int quietChanges)
    {
        lock (_gate) _ahead = (clock.GetTimestamp(), quietChanges);
    }

    /// <summary>Whether an ask is due now, which then is under way until its end.</summary>
    private bool TryBegin()
    {
        lock (_gate)
        {
            // A run that goes on asks often enough by itself.
            if (_isAsking || !IsOpen() || clock.GetElapsedTime(_allowedAt!.Value) < limits.RenewEvery) return false;

            return _isAsking = true;
        }
    }

    /// <summary>Takes in the answer to an ask for whoever moved at this moment.</summary>
    private void TakeAnswer(long movedAt, long askedAt, bool isAllowed, int quietChanges)
    {
        lock (_gate)
        {
            // A camera that closed on the way is a new opening, whose photos begin later than this.
            if (isAllowed && IsOpen() && _goesOn?.QuietChanges != quietChanges) _goesOn = (movedAt, quietChanges);
            _allowedAt = isAllowed ? askedAt : null;
        }
    }

    private void End()
    {
        lock (_gate) _isAsking = false;
    }

    /// <summary>Whether the last ask still holds the camera open. Only a holder of the gate calls it.</summary>
    private bool IsOpen() => _allowedAt is { } at && clock.GetElapsedTime(at) < limits.HoldsFor;
}
