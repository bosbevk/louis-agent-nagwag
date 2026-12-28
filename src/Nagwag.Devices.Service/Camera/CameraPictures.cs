using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.HeldBack;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Camera.Pace;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.TimedOut;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.Messages.Camera.Holes.Pace;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Camera;

/// <summary>
/// Takes a caller's picture: it holds the camera for it, says where the camera faced, and frees it again. A camera
/// that can't give one just now is answered as busy, or with the seconds left, which is no failure of the module.
/// </summary>
internal sealed class CameraPictures(
    ICamera camera, CameraWork work, PartCalls calls, CallersPace pace, TimeSpan deadline, PictureRequest usual)
{
    /// <summary>The part a picture asks.</summary>
    private static readonly DevicePart[] Module = [DevicePart.CameraModule];

    // A camera that may be kept open takes every picture with the lens held: a lens that searches between the pictures
    // of an open camera could blur just as somebody walks in.
    private readonly PictureRequest _usual = camera.MayKeepItsModuleOpen ? PictureRequest.Usual : usual;

    /// <summary>
    /// Takes one usual picture under the ticket the call was let in with, or says why none was taken. A call that was
    /// cancelled, or whose state ended, throws that instead.
    /// </summary>
    public async Task<Taking> TakeAsync(StateTicket ticket, CancellationToken cancellationToken)
    {
        // In a state left since the call was let in, or while the camera is busy, the camera isn't asked.
        if (!work.TryTake(CameraJob.Capture, ticket, cancellationToken, out var joined, out var notNow))
            return new Taking.Refused(notNow.Words, notNow.Code);

        // The joined token goes on to the camera, a fault the module reports, or a picture past its deadline, marks it
        // down, and the angle is read while the camera is still held, so no pan can move it between the picture and
        // the angle; however the picture ends, the camera is freed.
        try
        {
            // The pace is asked once the camera is held, so two callers at once can't both be let past it.
            if (await pace.FindWaitAsync() is { } wait)
                return RefuseAsTooSoon(wait, joined.Token);

            var frame = await calls.RunAsync(Module, TakeStillAsync, deadline, CallerRelease.WhenTheCallEnds,
                joined.Token);

            // A driver that answers after the call or its state ended answers for a state the camera has left, so
            // its picture is never kept, decided while the camera is still held.
            joined.Token.ThrowIfCancellationRequested();
            return new Taking.Taken(frame, camera.Aim);
        }
        catch (CameraBusyException)
        {
            // A call cancelled, or a state ended, meanwhile is answered as that, before the camera being busy.
            joined.Token.ThrowIfCancellationRequested();
            return new Taking.Refused(MessageText.Template(CameraToolMessage.ModuleBusy), ToolRefusal.CameraBusy);
        }
        catch (CameraHeldBackException heldBack) when (heldBack.Left is { } left)
        {
            return RefuseAsTooSoon(pace.WaitOf(left), joined.Token);
        }
        finally
        {
            work.Free();
            joined.Dispose();
        }
    }

    /// <summary>
    /// Takes one still, and has the callers' pace count from its end, however it ended. A camera that was busy or held
    /// back, or can't take such a picture, took none and isn't counted, but one that is down is, though it took none.
    /// </summary>
    private async Task<CameraFrame> TakeStillAsync(CancellationToken cancellationToken)
    {
        var tookNone = false;
        try
        {
            return await camera.CaptureAsync(_usual, cancellationToken);
        }
        catch (Exception refusal) when (refusal is CameraBusyException or CameraHeldBackException
                                        || PictureRequest.IsRefusedBy(refusal))
        {
            tookNone = true;
            throw;
        }
        finally
        {
            if (!tookNone) pace.NoteStillEnded();
        }
    }

    /// <summary>The answer to a caller who must wait, unless the call or its state has ended meanwhile.</summary>
    private static Taking.Refused RefuseAsTooSoon(CallersWait wait, CancellationToken callOrState)
    {
        callOrState.ThrowIfCancellationRequested();
        var tooSoon = new TooSoonHoles(wait.PaceInSeconds, wait.SecondsLeft);
        return new Taking.Refused(
            MessageText.Format(CameraToolMessage.TooSoon, tooSoon), ToolRefusal.TooSoon, wait.SecondsLeft);
    }

    /// <summary>What came of asking for a picture.</summary>
    public abstract record Taking
    {
        /// <summary>Only the two kinds below are takings.</summary>
        private Taking()
        {
        }

        /// <summary>The picture, and where the camera faced as it was taken.</summary>
        public sealed record Taken(CameraFrame Frame, AimAngles Aim) : Taking;

        /// <summary>
        /// No picture was taken, and why, in the words the caller reads, with its code when a program may act on it,
        /// and the seconds left when there are any to wait.
        /// </summary>
        public sealed record Refused(string Why, ToolRefusal? Code, int? SecondsLeft = null) : Taking;
    }
}
