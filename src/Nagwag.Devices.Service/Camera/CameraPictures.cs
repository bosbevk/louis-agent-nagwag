using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.HeldBack;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Tools;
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
internal sealed class CameraPictures(ICamera camera, CameraWork work, PartCalls calls, TimeSpan deadline)
{
    /// <summary>The part a picture asks.</summary>
    private static readonly DevicePart[] Module = [DevicePart.CameraModule];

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
            var frame = await calls.RunAsync(Module, token => camera.CaptureAsync(PictureRequest.Usual, token),
                deadline, CallerRelease.WhenTheCallEnds, joined.Token);

            // A driver that answers after the call or its state ended answers for a state the camera has left, so
            // its picture is never kept, decided while the camera is still held.
            joined.Token.ThrowIfCancellationRequested();
            return new Taking.Taken(frame, camera.Aim);
        }
        catch (CameraBusyException)
        {
            // A call cancelled, or a state ended, meanwhile is answered as that, before the camera being busy.
            joined.Token.ThrowIfCancellationRequested();
            return new Taking.Refused(MessageText.Template(CameraToolMessage.ModuleBusy), Code: null);
        }
        catch (CameraHeldBackException heldBack) when (heldBack.SecondsLeft is { } secondsLeft)
        {
            // The end of the call or of its state comes first here too.
            joined.Token.ThrowIfCancellationRequested();
            var tooSoon = new TooSoonHoles(secondsLeft);
            return new Taking.Refused(MessageText.Format(CameraToolMessage.TooSoon, tooSoon), Code: null);
        }
        finally
        {
            work.Free();
            joined.Dispose();
        }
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
        /// No picture was taken, and why, in the words the caller reads, with its code when a program may act on it.
        /// </summary>
        public sealed record Refused(string Why, ToolRefusal? Code) : Taking;
    }
}
