using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Camera.Pace;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.Messages.Camera.Holes;
using Nagwag.Devices.Service.Messages.Camera.Holes.WithoutMotors;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Tools;

/// <summary>
/// The camera's picture tool, offered over MCP by every device with a camera, whether it turns or not.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public sealed class CameraTools
{
    private readonly FrameStore _store;
    private readonly FrameAddress _address;
    private readonly CameraPictures _pictures;
    private readonly bool _turns;

    /// <summary>
    /// The picture's tool, for a camera that keeps its pictures here, does one job at a time by the work it is given,
    /// and is asked only at the callers' pace and through the calls that mark a failed part down, a picture within its
    /// deadline. Whether the device turns is for its kind to say, never for how far the camera reaches, which may be
    /// nowhere on motors too. A caller's picture is the usual one as this device asks for it.
    /// </summary>
    public CameraTools(ICamera camera, FrameStore store, FrameAddress address, CameraWork work, PartCalls calls,
        CallersPace pace, TimeSpan captureDeadline, bool turns, PictureRequest usual)
    {
        _store = store;
        _address = address;
        _turns = turns;
        _pictures = new CameraPictures(camera, work, calls, pace, captureDeadline, usual);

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
            McpServerTool.Create(typeof(CameraTools).GetMethod(nameof(CaptureFrameAsync))!, this, captureFrame)
        ];
    }

    /// <summary>The tools, as an MCP server lists and calls them.</summary>
    public IReadOnlyList<McpServerTool> ServerTools { get; }

    /// <summary>
    /// Takes a picture where the camera faces, keeps it, and answers a link to read it with when and where it was
    /// taken; refused while the camera is busy, or when the picture is too large to keep, and never kept when it
    /// comes back after the call or its state ended.
    /// </summary>
    [Description("""
        Takes one picture where the camera faces now. Answers a link to the JPEG, read with resources/read while the
        device still keeps it, and when and where it was taken.
        """)]
    public async Task<CallToolResult> CaptureFrameAsync(
        RequestContext<CallToolRequestParams> call, CancellationToken cancellationToken)
    {
        var ticket = AdmittedCall.TicketFor(call, DeviceTool.CameraCaptureFrame);

        var taking = await _pictures.TakeAsync(ticket, cancellationToken);
        return taking switch
        {
            CameraPictures.Taking.Taken taken => KeepAndLink(taken.Frame, taken.Aim, ticket),
            CameraPictures.Taking.Refused refused =>
                RefusedAnswer.Create(refused.Why, refused.Code, refused.SecondsLeft),
            _ => throw new ArgumentOutOfRangeException(nameof(taking), taking, null)
        };
    }

    /// <summary>Keeps a picture under its call's ticket, and answers its link, when and where it was taken.</summary>
    private CallToolResult KeepAndLink(CameraFrame frame, AimAngles aim, StateTicket ticket)
    {
        // The store keeps every picture but one larger than all it may hold, which is refused, naming both sizes.
        var stamp = FrameStamp.Of(ticket);
        if (!_store.TryKeep(frame, stamp, out var id))
        {
            var tooLarge = new FrameTooLargeHoles(frame.Jpeg.Length, _store.Limits.MaxBytes);
            return RefusedAnswer.Create(MessageText.Format(CameraToolMessage.FrameTooLarge, tooLarge), code: null);
        }

        var link = new ResourceLinkBlock
        {
            Uri = _address.Write(id),
            Name = id.ToString(),
            MimeType = FrameResource.MimeType,
            Size = frame.Jpeg.Length
        };
        var line = new TextContentBlock { Text = _turns ? DescribeAimed(frame, aim) : DescribeFixed(frame) };
        return new CallToolResult { Content = [link, line] };
    }

    /// <summary>When this picture was taken, and both angles the camera faced.</summary>
    private static string DescribeAimed(CameraFrame frame, AimAngles aim)
    {
        var taken = FrameTakenHoles.Of(frame, aim);
        return MessageText.Format(CameraToolMessage.FrameTaken, taken);
    }

    /// <summary>When this picture was taken, by a camera that has no angle to tell of.</summary>
    private static string DescribeFixed(CameraFrame frame)
    {
        var taken = FrameTakenFixedHoles.HolesOf(frame);
        return MessageText.Format(CameraToolMessage.FrameTakenFixed, taken);
    }
}
