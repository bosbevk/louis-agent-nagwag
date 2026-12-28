using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Notes;

namespace Nagwag.Devices.Drivers.Camera.Notes;

/// <summary>
/// Tells the camera's journal what its driver finds, each trouble that lasts only once. Nobody who tells it something
/// ever waits for that journal, so one that hangs holds up no look at the camera's heat.
/// </summary>
internal sealed class CameraNotes(ICameraJournal journal, TimeProvider clock)
{
    /// <summary>How long a stop waits for its last notes, which a journal that works writes in a moment.</summary>
    private static readonly TimeSpan LongestWaitAtAStop = TimeSpan.FromSeconds(1);

    private readonly NoteQueue<CameraNote> _queue = new(journal.Write);
    private readonly Lock _gate = new();
    private CameraLoss? _notedLoss;
    private bool _notedLeftOn;
    private (int Id, CameraCause Cause)? _notedProgram;
    private bool _lastRoundEndedWell = true;

    // Why stills have failed since the last good one, each told already, and whether the last look couldn't be taken.
    private readonly HashSet<CameraCause> _notedCauses = [];
    private bool _notedUnread;

    /// <summary>Ends once the journal has been given every note made so far.</summary>
    public Task AllWritten => _queue.AllWritten;

    /// <summary>
    /// Notes the loss of an open camera, and a camera that stays on after its program, each once.
    /// </summary>
    public void WriteTrouble(CameraLoss? lost, bool isLeftOn)
    {
        if (lost is not null && TakeNewLoss(lost))
            Write(new CameraNote(DevicePart.CameraModule, CameraFinding.CameraLost, lost.Failure));
        if (TakeLeftOn(isLeftOn))
            Write(new CameraNote(DevicePart.CameraModule, CameraFinding.StaysOn));
    }

    /// <summary>
    /// Notes a still that failed, each cause once until a still has come back, so a camera that stays broken doesn't
    /// fill the log. One is told already as the loss that everyone who waited heard of, or as somebody else's program.
    /// </summary>
    public void WriteFailedStill(CaptureFailedException failed)
    {
        if (IsNoted(failed)) return;

        // A program is told by who it is, so one that goes and comes back is told again whatever the stills do.
        bool isNew = failed.Program is null ? TakeNewCause(failed.Cause) : TakeNewProgram(failed);
        if (isNew) Write(new CameraNote(DevicePart.CameraModule, CameraFinding.StillFailed, failed));
    }

    /// <summary>Forgets why stills failed, since one has come back, so the next that fails is told again.</summary>
    public void ForgetFailures()
    {
        lock (_gate)
            _notedCauses.Clear();
    }

    /// <summary>
    /// Notes somebody else's program that a look found, once for each program and each way it is in the way, and a look
    /// that couldn't be taken, once until one could. A program that has gone is told again if it comes back.
    /// </summary>
    public void WriteLook(CaptureFailedException? found)
    {
        bool isUnread = found is { IsSomebodyElses: false };
        if (TakeUnread(isUnread)) Write(new CameraNote(DevicePart.CameraModule, CameraFinding.StillFailed, found));
        if (isUnread) return;

        if (TakeNewProgram(found))
            Write(new CameraNote(DevicePart.CameraModule, CameraFinding.AnotherProgram, found));
    }

    /// <summary>
    /// Notes what a round of the watch saw as any look is noted, if it looked for anybody. One that couldn't look is
    /// noted once, until a round has ended well.
    /// </summary>
    public void WriteRound(bool hasLooked, CaptureFailedException? found)
    {
        bool endedWell = found is not { IsSomebodyElses: false };
        if (TakeRound(endedWell) && hasLooked) WriteLook(found);
    }

    /// <summary>Notes a round of the watch that broke, with what broke it, once until one has ended well.</summary>
    public void WriteBrokenRound(Exception broke)
    {
        if (!TakeRound(endedWell: false)) return;

        var failure = new CaptureFailedException(CameraCause.ReadFailed, null, broke);
        Write(new CameraNote(DevicePart.CameraModule, CameraFinding.RoundBroke, failure));
    }

    /// <summary>Has the journal write this note soon, and never waits for it, whatever the journal does.</summary>
    public void Write(CameraNote note) => _queue.Hand(note);

    /// <summary>
    /// Ends as this stop does, once its last notes are written too, so the program's end can't cut those off. It waits
    /// for them 1 second at most, and never past the stop's own deadline.
    /// </summary>
    public async Task WriteOutAfterAsync(Task stop, CancellationToken cancellationToken)
    {
        try
        {
            await stop;
        }
        finally
        {
            // A journal that hangs costs the stop this second and nothing else.
            await AllWritten.WaitAsync(LongestWaitAtAStop, clock, cancellationToken)
                .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    /// <summary>Keeps a loss as the last one noted, and answers whether it is one not noted before.</summary>
    private bool TakeNewLoss(CameraLoss loss)
    {
        lock (_gate)
        {
            // The whole loss is compared, since two can be over at the same moment. It is never forgotten, or a loss
            // still told of while the camera is mended would be noted again.
            bool isNew = loss != _notedLoss;
            _notedLoss = loss;
            return isNew;
        }
    }

    /// <summary>
    /// Keeps whether the camera is on though its program is gone, and answers whether that is new, so it is noted once
    /// each time it begins.
    /// </summary>
    private bool TakeLeftOn(bool isLeftOn)
    {
        lock (_gate)
        {
            bool isNew = isLeftOn && !_notedLeftOn;
            _notedLeftOn = isLeftOn;
            return isNew;
        }
    }

    /// <summary>Keeps why a still failed as noted, and answers whether it wasn't since the last good one.</summary>
    private bool TakeNewCause(CameraCause cause)
    {
        lock (_gate)
            return _notedCauses.Add(cause);
    }

    /// <summary>Keeps whether the last look couldn't be taken, and answers whether that is new.</summary>
    private bool TakeUnread(bool isUnread)
    {
        lock (_gate)
        {
            bool isNew = isUnread && !_notedUnread;
            _notedUnread = isUnread;
            return isNew;
        }
    }

    /// <summary>
    /// Keeps the program a look found as the last one noted, or none, and answers whether it is there anew. Its memory
    /// changes all the time, so that alone makes it no other.
    /// </summary>
    private bool TakeNewProgram(CaptureFailedException? found)
    {
        lock (_gate)
        {
            var seen = found?.Program is { } program ? (program.Id, found.Cause) : ((int, CameraCause)?)null;
            bool isNew = seen is not null && seen != _notedProgram;
            _notedProgram = seen;
            return isNew;
        }
    }

    /// <summary>
    /// Keeps whether the last round of the watch ended well, and answers whether there may be anything to tell of it:
    /// always when it did, and else only when the round before it had.
    /// </summary>
    private bool TakeRound(bool endedWell)
    {
        lock (_gate)
        {
            bool isWorthTelling = endedWell || _lastRoundEndedWell;
            _lastRoundEndedWell = endedWell;
            return isWorthTelling;
        }
    }

    /// <summary>Whether this failure is the very one of the loss last noted, not another of the same kind.</summary>
    private bool IsNoted(CaptureFailedException failure)
    {
        lock (_gate)
            return ReferenceEquals(failure, _notedLoss?.Failure);
    }
}
