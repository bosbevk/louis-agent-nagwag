using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Hardware;

namespace Nagwag.Devices.Drivers.Camera.Notes;

/// <summary>
/// Tells the camera's journal what its driver finds, each trouble that lasts only once, whatever goes wrong there.
/// </summary>
internal sealed class CameraNotes(ICameraJournal journal)
{
    private readonly Lock _gate = new();
    private CameraLoss? _notedLoss;
    private bool _notedLeftOn;
    private (int Id, CameraCause Cause)? _notedProgram;
    private bool _lastRoundEndedWell = true;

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
    /// Notes a still that failed, unless everyone who waited on a lost camera heard of that one loss, or it names
    /// somebody else's program, and that is told already.
    /// </summary>
    public void WriteFailedStill(CaptureFailedException failed)
    {
        bool isToldAlready = IsNoted(failed) || (failed.Program is not null && !TakeNewProgram(failed));
        if (!isToldAlready)
            Write(new CameraNote(DevicePart.CameraModule, CameraFinding.StillFailed, failed));
    }

    /// <summary>
    /// Notes somebody else's program that a look found, once for each program and each way it is in the way, and every
    /// look that couldn't be taken. A program that has gone is told again if it comes back.
    /// </summary>
    public void WriteLook(CaptureFailedException? found)
    {
        if (found is { IsSomebodyElses: false })
        {
            WriteFailedStill(found);
            return;
        }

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

    /// <summary>Sends the journal a note, outside any lock; what the journal does wrong is its own.</summary>
    public void Write(CameraNote note)
    {
        try
        {
            journal.Write(note);
        }
        catch (Exception)
        {
            // The journal is the program's; a failure to write a note never changes what the camera does.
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
