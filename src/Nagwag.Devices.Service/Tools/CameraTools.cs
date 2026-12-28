using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Camera.Pace;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Frames.Strip;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.Messages.Camera.Holes;
using Nagwag.Devices.Service.Messages.Camera.Holes.WithoutMotors;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tools.Adjusting;
using Nagwag.Devices.Service.Tools.Adjusting.Answering;
using Nagwag.Devices.Service.Tools.Adjusting.Reading;

namespace Nagwag.Devices.Service.Tools;

/// <summary>
/// The camera's two picture tools, offered over MCP by every device with a camera, whether it turns or not: the usual
/// picture, and one with settings of its own that gives way to other work.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public sealed class CameraTools
{
    private readonly ICamera _camera;
    private readonly FrameStore _store;
    private readonly FrameAddress _address;
    private readonly CameraPictures _pictures;
    private readonly bool _turns;

    /// <summary>
    /// The tools of a camera that keeps its pictures here, each picture within this deadline and an ordinary one asked
    /// for as this device's usual. Whether the device turns is for its kind to say, never for how far the camera
    /// reaches, which may be nowhere on motors too.
    /// </summary>
    public CameraTools(ICamera camera, FrameStore store, FrameAddress address, CameraWork work, PartCalls calls,
        CallersPace pace, TimeSpan captureDeadline, bool turns, PictureRequest usual)
    {
        _camera = camera;
        _store = store;
        _address = address;
        _turns = turns;
        _pictures = new CameraPictures(camera, work, calls, pace, captureDeadline, usual);

        // The package would show no arguments for the adjusted one, which reads its own strictly. So its schema is set.
        var adjusted = PictureTool(
            nameof(CaptureAdjustedAsync), DeviceTool.CameraCaptureAdjusted, "camera.capture_adjusted");
        adjusted.ProtocolTool.InputSchema = ArgumentForm.CreateSchemaOf<AdjustedPictureArguments>();
        ServerTools =
        [
            PictureTool(nameof(CaptureFrameAsync), DeviceTool.CameraCaptureFrame, "camera.capture_frame"),
            adjusted
        ];
    }

    /// <summary>The tools, as an MCP server lists and calls them.</summary>
    public IReadOnlyList<McpServerTool> ServerTools { get; }

    /// <summary>What puts the strip under each photo, or none on a device whose strip is switched off.</summary>
    public FrameStrip? Strip { get; init; }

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
        var calledAt = NoteCall();
        var ticket = AdmittedCall.TicketFor(call, DeviceTool.CameraCaptureFrame);

        var taking = await _pictures.TakeAsync(ticket, cancellationToken);
        return await AnswerAsync(taking, calledAt, ticket, adjusted: null, cancellationToken);
    }

    /// <summary>
    /// Takes one picture with settings of its own, once they are read strictly, and keeps it as any other. It is
    /// called off when other work needs the camera, and says so.
    /// </summary>
    [Description("""
        Takes one picture where the camera faces now, with settings of its own that hold for this picture alone. Every
        group may be left out, and what is left out is as usual. For the camera's usual picture use
        camera_capture_frame, which comes first: this one is called off when other work needs the camera.
        Limits: a part at least 0.08 of the view wide and high; a width of 368 to 2304 pixels, a multiple of 16, and a
        height of 64 to 1296, which follows from the width and the part's shape; light from -3 to 3; sharpness from 0 to
        4; a lens distance from 0 to 10 dioptres. A value outside them is refused, never changed to fit.
        Both sides of a picture are multiples of 16. To fill them without stretching anything it shows a little more
        than the part asked for, or a little less of a part that fills the view, and the answer says what it shows.
        The device may put a strip with its name and the time under it. No size here or in the answer counts it.
        Answers a link to the JPEG, read with resources/read while the device still keeps it, when and where it was
        taken, and what the camera says of its focus, the part it shows and its real pixels.
        """)]
    public async Task<CallToolResult> CaptureAdjustedAsync(
        RequestContext<CallToolRequestParams> call, CancellationToken cancellationToken)
    {
        var calledAt = NoteCall();
        var ticket = AdmittedCall.TicketFor(call, DeviceTool.CameraCaptureAdjusted);

        // Read before the camera is asked for, so a call that can't be read is in nobody's way.
        if (!AdjustedPictureReader.TryRead(call.Params.Arguments, _camera.Limits, out var request, out var refusal))
            return RefusedAnswer.Create(refusal, code: null);

        var taking = await _pictures.BorrowAsync(request, ticket, cancellationToken);
        return await AnswerAsync(taking, calledAt, ticket, request, cancellationToken);
    }

    /// <summary>
    /// The tool this method serves. A picture only looks, so it changes and destroys nothing, but each one is a new
    /// picture of the world outside.
    /// </summary>
    private McpServerTool PictureTool(string method, DeviceTool name, string title)
    {
        var picture = new McpServerToolCreateOptions
        {
            Name = name.Wire(),
            Title = title,
            ReadOnly = true,
            Destructive = false,
            Idempotent = false,
            OpenWorld = true
        };
        return McpServerTool.Create(typeof(CameraTools).GetMethod(method)!, this, picture);
    }

    /// <summary>
    /// When this call came in, taken before anything it may wait for, since its strip gets only the time that is left.
    /// Without a strip nobody asks.
    /// </summary>
    private long NoteCall() => Strip?.NoteCall() ?? 0;

    /// <summary>
    /// What the caller hears: the picture's link, or why there is none. An adjusted picture is answered with what was
    /// asked for it, and an ordinary one with nothing.
    /// </summary>
    private async Task<CallToolResult> AnswerAsync(CameraPictures.Taking taking, long calledAt, StateTicket ticket,
        PictureRequest? adjusted, CancellationToken cancellationToken)
    {
        switch (taking)
        {
            case CameraPictures.Taking.Taken taken:
                var (frame, strip) = await FinishAsync(taken.Frame, calledAt, ticket, cancellationToken);
                return KeepAndLink(frame, taken.Aim, strip, ticket, adjusted);
            case CameraPictures.Taking.Refused refused:
                return RefusedAnswer.Create(refused.Why, refused.Code, refused.SecondsLeft);
            default:
                throw new ArgumentOutOfRangeException(nameof(taking), taking, null);
        }
    }

    /// <summary>
    /// The photo as it is given out, with its strip where one can be put on, and what became of that. A call or a state
    /// that ended meanwhile throws, so its photo is never kept.
    /// </summary>
    private async Task<(CameraFrame Frame, StripReply Strip)> FinishAsync(
        CameraFrame frame, long calledAt, StateTicket ticket, CancellationToken cancellationToken)
    {
        if (Strip is null)
            return (frame, StripReply.WithoutStrip(StripOutcome.SwitchedOff));

        // The camera is free by now, so the drawing holds nobody else up, and its state may have been left since.
        using var untilEnded = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, ticket.Lease);
        var given = await Strip.PutOnAsync(frame, calledAt, untilEnded.Token);

        // A photo that comes back without its strip needn't have looked at the token once more.
        untilEnded.Token.ThrowIfCancellationRequested();
        return (given.Frame, given.WriteReply());
    }

    /// <summary>
    /// Keeps a picture under its call's ticket, and answers its link, when and where it was taken, why it has no strip
    /// if it has none, and for one with settings of its own what the camera says of it.
    /// </summary>
    private CallToolResult KeepAndLink(
        CameraFrame frame, AimAngles aim, StripReply strip, StateTicket ticket, PictureRequest? adjusted)
    {
        // The store keeps every picture but one larger than all it may hold, which is refused, naming both sizes.
        var stamp = FrameStamp.Of(ticket, isAdjusted: adjusted is not null);
        if (!_store.TryKeep(frame, stamp, out var id))
        {
            var tooLarge = new FrameTooLargeHoles(frame.Jpeg.Length, _store.Limits.MaxBytes);
            return RefusedAnswer.Create(MessageText.Format(CameraToolMessage.FrameTooLarge, tooLarge), code: null);
        }

        // A program reads its values here, and the mark from the stamp, so the two can't differ.
        var reply = new FrameReply(frame.TakenAtUtc, _turns ? aim : null, stamp.IsAdjusted, frame.Reading, strip);
        var link = new ResourceLinkBlock
        {
            Uri = _address.Write(id),
            Name = id.ToString(),
            MimeType = FrameResource.MimeType,
            Size = frame.Jpeg.Length,
            Meta = reply.WriteMeta()
        };
        string?[] sentences =
        [
            _turns ? DescribeAimed(frame, aim) : DescribeFixed(frame),
            FindMissingWords(strip.Outcome),
            adjusted is null ? null : AdjustedPictureWords.Describe(frame.Reading, adjusted.Focus)
        ];
        var words = string.Join(' ', sentences.OfType<string>());
        return new CallToolResult { Content = [link, new TextContentBlock { Text = words }] };
    }

    /// <summary>Why a photo has no strip, or nothing when it has one.</summary>
    private static string? FindMissingWords(StripOutcome strip) => strip switch
    {
        StripOutcome.PutOn => null,
        StripOutcome.SwitchedOff => MessageText.Template(CameraToolMessage.StripSwitchedOff),
        StripOutcome.NotPutOn => MessageText.Template(CameraToolMessage.StripNotPutOn),
        _ => throw new ArgumentOutOfRangeException(nameof(strip), strip, null)
    };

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
