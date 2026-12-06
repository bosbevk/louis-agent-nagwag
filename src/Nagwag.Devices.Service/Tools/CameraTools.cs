using System.ComponentModel;
using System.Globalization;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Messages;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.Messages.Camera.Holes;

namespace Nagwag.Devices.Service.Tools;

/// <summary>
/// The camera's tools, offered over MCP. A pan past the camera's range, or one while the camera is still turning, is
/// refused here before the camera is asked, so it can't be told to go where it mustn't, whatever the caller's model
/// says.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public sealed class CameraTools
{
    private readonly PanLimits _limits;
    private readonly ICameraPan _camera;
    private readonly CameraMotion _motion = new();

    /// <summary>The camera's tools, for a camera that turns within these limits.</summary>
    public CameraTools(PanLimits limits, ICameraPan camera)
    {
        _limits = limits;
        _camera = camera;

        // Turning changes the world outside the program and destroys nothing, and the same angle twice leaves the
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
        ServerTools = [McpServerTool.Create(typeof(CameraTools).GetMethod(nameof(SetPanAsync))!, this, setPan)];
    }

    /// <summary>The tools, as an MCP server lists and calls them.</summary>
    public IReadOnlyList<McpServerTool> ServerTools { get; }

    /// <summary>
    /// Turns the camera to an angle, or refuses without asking it: first an angle past its range, then any pan while
    /// it is turning.
    /// </summary>
    [Description("""
        Turns the camera to face an absolute angle, not by an amount. Answers the angle the camera now faces.
        """)]
    public async Task<CallToolResult> SetPanAsync(
        [Description("""
            The angle in degrees: 0 is straight ahead, negative is left, positive is right. The device checks it
            against the camera's range.
            """)]
        int degrees,
        CancellationToken cancellationToken)
    {
        // Past the range the camera is never asked: the caller hears why, marked as an error, so it can't be read as
        // a turn that happened.
        if (!_limits.Allows(degrees))
        {
            var pastLimit = new PanPastLimitHoles(degrees, _limits.MinDegrees, _limits.MaxDegrees);
            var refusal = MessageText.Format(CameraToolMessage.PanPastLimit, pastLimit);
            return Answer(refusal, isError: true);
        }

        // While the camera is turning, the next pan is refused, naming where it is going, and the camera isn't asked.
        if (!_motion.TryTake(degrees, out var turningTo))
        {
            var turning = new CameraTurningHoles(turningTo);
            var busy = MessageText.Format(CameraToolMessage.CameraTurning, turning);
            return Answer(busy, isError: true);
        }

        // The call's token goes on to the camera, so a cancelled call stops the motor; however the pan ends, the
        // camera is freed for the next one.
        try
        {
            await _camera.PanToAsync(degrees, cancellationToken);
        }
        finally
        {
            _motion.Free();
        }

        return Answer(_camera.Degrees.ToString(CultureInfo.InvariantCulture), isError: false);
    }

    /// <summary>A tool's answer in words, marked as an error when the camera did not do what was asked.</summary>
    private static CallToolResult Answer(string text, bool isError) =>
        new()
        {
            Content = [new TextContentBlock { Text = text }],
            IsError = isError
        };
}
