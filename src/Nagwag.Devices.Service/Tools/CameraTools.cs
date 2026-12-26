using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.TimedOut;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.Messages.Camera.Holes;

namespace Nagwag.Devices.Service.Tools;

/// <summary>
/// The camera's tools, offered over MCP. A pan or a tilt past its axis's range, or one while the camera is busy, is
/// refused here before the camera is asked, so it can't be told to go where it mustn't, whatever the caller's model
/// says.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public sealed class CameraTools
{
    /// <summary>The part a pan or a tilt asks.</summary>
    private static readonly DevicePart[] Head = [DevicePart.HeadPosition];

    /// <summary>The part a picture asks.</summary>
    private static readonly DevicePart[] Module = [DevicePart.CameraModule];

    private readonly AimReach _ranges;
    private readonly ICamera _camera;
    private readonly FrameStore _store;
    private readonly FrameAddress _address;
    private readonly CameraWork _work;
    private readonly PartCalls _calls;
    private readonly TimeSpan _captureDeadline;
    private readonly TimeSpan _aimDeadline;

    /// <summary>
    /// The camera's tools, for a camera that moves within these ranges, keeps its pictures here, does one job at a
    /// time by the work it is given, and is asked only through the calls that mark a failed part down, a picture and
    /// an aim each within its own deadline.
    /// </summary>
    public CameraTools(AimReach ranges, ICamera camera, FrameStore store, FrameAddress address, CameraWork work,
        PartCalls calls, TimeSpan captureDeadline, TimeSpan aimDeadline)
    {
        _ranges = ranges;
        _camera = camera;
        _store = store;
        _address = address;
        _work = work;
        _calls = calls;
        _captureDeadline = captureDeadline;
        _aimDeadline = aimDeadline;

        // A move changes the world outside the program and destroys nothing, and the same angle twice leaves the
        // camera where once did.
        var setPan = new McpServerToolCreateOptions
        {
            Name = DeviceTool.CameraSetPan.Wire(),
            Title = "camera.set_pan",
            ReadOnly = false,
            Destructive = false,
            Idempotent = true,
            OpenWorld = true
        };
        var setTilt = new McpServerToolCreateOptions
        {
            Name = DeviceTool.CameraSetTilt.Wire(),
            Title = "camera.set_tilt",
            ReadOnly = false,
            Destructive = false,
            Idempotent = true,
            OpenWorld = true
        };
        // A picture only looks, so it changes and destroys nothing, but each one is a new picture of the world
        // outside.
        var captureFrame = new McpServerToolCreateOptions
        {
            Name = DeviceTool.CameraCaptureFrame.Wire(),
            Title = "camera.capture_frame",
            ReadOnly = true,
            Destructive = false,
            Idempotent = false,
            OpenWorld = true
        };
        ServerTools =
        [
            McpServerTool.Create(typeof(CameraTools).GetMethod(nameof(SetPanAsync))!, this, setPan),
            McpServerTool.Create(typeof(CameraTools).GetMethod(nameof(SetTiltAsync))!, this, setTilt),
            McpServerTool.Create(typeof(CameraTools).GetMethod(nameof(CaptureFrameAsync))!, this, captureFrame)
        ];
    }

    /// <summary>The tools, as an MCP server lists and calls them.</summary>
    public IReadOnlyList<McpServerTool> ServerTools { get; }

    /// <summary>Turns the camera to a pan angle, keeping its tilt, or refuses without asking it.</summary>
    [Description("""
        Turns the camera to face an absolute pan angle, not by an amount, keeping its tilt, or bringing the tilt to the
        nearest end of its range when it is outside it. Answers the pan and the tilt the camera now faces.
        """)]
    public Task<CallToolResult> SetPanAsync(
        [Description("""
            The angle in degrees: 0 is straight ahead, negative is left, positive is right. The device checks it
            against the camera's range.
            """)]
        int degrees,
        RequestContext<CallToolRequestParams> call,
        CancellationToken cancellationToken) =>
        MoveAsync(AimAxis.Pan, DeviceTool.CameraSetPan, degrees, call, cancellationToken);

    /// <summary>Tilts the camera to a tilt angle, keeping its pan, or refuses without asking it.</summary>
    [Description("""
        Tilts the camera to face an absolute tilt angle, not by an amount, keeping its pan, or bringing the pan to the
        nearest end of its range when it is outside it. Answers the pan and the tilt the camera now faces.
        """)]
    public Task<CallToolResult> SetTiltAsync(
        [Description("""
            The angle in degrees: 0 is the camera's home angle, negative is down, positive is up. The device checks it
            against the camera's range.
            """)]
        int degrees,
        RequestContext<CallToolRequestParams> call,
        CancellationToken cancellationToken) =>
        MoveAsync(AimAxis.Tilt, DeviceTool.CameraSetTilt, degrees, call, cancellationToken);

    /// <summary>
    /// Moves one axis of the head to an angle and keeps the other, or refuses without asking the camera: first an
    /// angle past that axis's range, then any move while the camera is busy.
    /// </summary>
    private async Task<CallToolResult> MoveAsync(AimAxis axis, DeviceTool tool, int degrees,
        RequestContext<CallToolRequestParams> call, CancellationToken cancellationToken)
    {
        var ticket = AdmittedCall.TicketFor(call, tool);

        // Past the axis's range the camera is never asked: the caller hears why, marked as an error, so it can't be
        // read as a move that happened.
        var range = _ranges.For(axis);
        if (!range.Allows(degrees))
        {
            var pastLimit = new AimPastLimitHoles(axis.Wire(), degrees, range.MinDegrees, range.MaxDegrees);
            var refusal = MessageText.Format(CameraToolMessage.AimPastLimit, pastLimit);
            return Answer(refusal, isError: true);
        }

        // In a state left since the call was let in, or while the camera is busy, the move is refused, saying why,
        // and the camera isn't asked.
        var move = CameraJob.Move(axis, degrees);
        if (!_work.TryTake(move, ticket, cancellationToken, out var joined, out var notNow))
            return Answer(notNow, isError: true);

        // The call's token, joined to the state's lease, goes on to the camera, so a cancelled call or a state that
        // ends stops the motor, and a fault the head reports, or a move past the aim's deadline, marks it down;
        // however the move ends, the camera is freed for the next one. The other axis is read only once the job holds
        // the camera, so no other move can change it, and kept as it is, or brought to its range's nearest end when
        // the head was left outside it, so the one aim the camera is sent sits inside both ranges. Where the head
        // stopped is read while it is held.
        AimAngles reached;
        try
        {
            var kept = _camera.Aim;
            var aim = axis switch
            {
                AimAxis.Pan => new AimAngles(degrees, _ranges.Tilt.Nearest(kept.TiltDegrees)),
                AimAxis.Tilt => new AimAngles(_ranges.Pan.Nearest(kept.PanDegrees), degrees),
                _ => throw new ArgumentOutOfRangeException(nameof(axis), axis, null)
            };
            await _calls.RunAsync(Head, token => _camera.AimAtAsync(aim, token), _aimDeadline,
                CallerRelease.WhenTheCallEnds, joined.Token);
            reached = _camera.Aim;
        }
        finally
        {
            _work.Free();
            joined.Dispose();
        }

        var aimed = CameraAimedHoles.Of(reached);
        return Answer(MessageText.Format(CameraToolMessage.CameraAimed, aimed), isError: false);
    }

    /// <summary>
    /// Takes a picture where the camera faces, keeps it, and answers a link to read it with when and where it was
    /// taken; refused while the camera is busy, or when the picture is too large to keep, and never kept when it
    /// comes back after the call or its state ended.
    /// </summary>
    [Description("""
        Takes one picture where the camera faces now. Answers a link to the JPEG, read with resources/read for ten
        minutes, and when and where it was taken.
        """)]
    public async Task<CallToolResult> CaptureFrameAsync(
        RequestContext<CallToolRequestParams> call, CancellationToken cancellationToken)
    {
        var ticket = AdmittedCall.TicketFor(call, DeviceTool.CameraCaptureFrame);

        // In a state left since the call was let in, or while the camera is busy, the picture is refused, saying why,
        // and the camera isn't asked.
        if (!_work.TryTake(CameraJob.Capture, ticket, cancellationToken, out var joined, out var notNow))
            return Answer(notNow, isError: true);

        // The joined token goes on to the camera, a fault the module reports, or a picture past its deadline, marks it
        // down, and the angle is read while the camera is still held, so no pan can move it between the picture and
        // the angle; however the picture ends, the camera is freed.
        CameraFrame frame;
        AimAngles aim;
        try
        {
            frame = await _calls.RunAsync(Module, token => _camera.CaptureAsync(PictureRequest.Usual, token),
                _captureDeadline, CallerRelease.WhenTheCallEnds, joined.Token);

            // A driver that answers after the call or its state ended answers for a state the camera has left, so
            // its picture is never kept, decided while the camera is still held.
            joined.Token.ThrowIfCancellationRequested();
            aim = _camera.Aim;
        }
        finally
        {
            _work.Free();
            joined.Dispose();
        }

        // The store keeps every picture but one larger than all it may hold, which is refused, naming both sizes.
        var stamp = FrameStamp.Of(ticket);
        if (!_store.TryKeep(frame, stamp, out var id))
        {
            var tooLarge = new FrameTooLargeHoles(frame.Jpeg.Length, _store.Limits.MaxBytes);
            return Answer(MessageText.Format(CameraToolMessage.FrameTooLarge, tooLarge), isError: true);
        }

        var link = new ResourceLinkBlock
        {
            Uri = _address.Write(id),
            Name = id.ToString(),
            MimeType = FrameResource.MimeType,
            Size = frame.Jpeg.Length
        };
        var taken = FrameTakenHoles.Of(frame, aim);
        var line = new TextContentBlock { Text = MessageText.Format(CameraToolMessage.FrameTaken, taken) };
        return new CallToolResult { Content = [link, line] };
    }

    /// <summary>A tool's answer in words, marked as an error when the camera did not do what was asked.</summary>
    private static CallToolResult Answer(string text, bool isError) =>
        new()
        {
            Content = [new TextContentBlock { Text = text }],
            IsError = isError
        };
}
