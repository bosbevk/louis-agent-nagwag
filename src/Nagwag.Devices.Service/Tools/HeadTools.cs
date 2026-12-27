using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.TimedOut;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.Messages.Camera.Holes;

namespace Nagwag.Devices.Service.Tools;

/// <summary>
/// The tools that turn the camera's head, offered over MCP only by a device whose camera turns. A pan or a tilt past
/// its axis's range, or one while the camera is busy, is refused here before the camera is asked, so it can't be told
/// to go where it mustn't, whatever the caller's model says.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public sealed class HeadTools
{
    /// <summary>The part a pan or a tilt asks.</summary>
    private static readonly DevicePart[] Head = [DevicePart.HeadPosition];

    private readonly AimReach _ranges;
    private readonly ICamera _camera;
    private readonly CameraWork _work;
    private readonly PartCalls _calls;
    private readonly TimeSpan _aimDeadline;

    /// <summary>
    /// The head's tools, for a camera that moves within these ranges, does one job at a time by the work it is given,
    /// and is asked only through the calls that mark a failed head down, each aim within its deadline.
    /// </summary>
    public HeadTools(AimReach ranges, ICamera camera, CameraWork work, PartCalls calls, TimeSpan aimDeadline)
    {
        _ranges = ranges;
        _camera = camera;
        _work = work;
        _calls = calls;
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
        ServerTools =
        [
            McpServerTool.Create(typeof(HeadTools).GetMethod(nameof(SetPanAsync))!, this, setPan),
            McpServerTool.Create(typeof(HeadTools).GetMethod(nameof(SetTiltAsync))!, this, setTilt)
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
            return RefusedAnswer.Create(refusal, code: null);
        }

        // In a state left since the call was let in, or while the camera is busy, the move is refused, saying why,
        // and the camera isn't asked.
        var move = CameraJob.Move(axis, degrees);
        if (!_work.TryTake(move, ticket, cancellationToken, out var joined, out var notNow))
            return RefusedAnswer.Create(notNow.Words, notNow.Code);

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
        var facing = new TextContentBlock { Text = MessageText.Format(CameraToolMessage.CameraAimed, aimed) };
        return new CallToolResult
        {
            Content = [facing],
            IsError = false
        };
    }
}
