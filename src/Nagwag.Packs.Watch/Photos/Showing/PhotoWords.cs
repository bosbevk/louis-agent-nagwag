using LouisAgent.Abstractions.Guardrails.Frames;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Packs.Watch.Messages.PhotoTool;
using Nagwag.Packs.Watch.Messages.PhotoTool.Holes;
using Nagwag.Packs.Watch.Photos.Failures;

namespace Nagwag.Packs.Watch.Photos.Showing;

/// <summary>
/// What the AI hears of a photo that one of our tools took, the same whichever tool that was: our own words first, and
/// what the Eye said after them in a frame.
/// </summary>
/// <param name="tool">The tool's name, which its frames carry.</param>
internal sealed class PhotoWords(string tool)
{
    /// <summary>What became of this photo on the person's screen, with what the Eye says of it.</summary>
    public string TellShown(EyePhoto photo, string? whyNot)
    {
        // The Eye writes its time in UTC, and the AI is given the person's own.
        var framed = Frame(LocalTimes.Ready(photo.Said, TimeProvider.System));
        if (whyNot is null)
        {
            // A strip shows the time too, so the AI is told which of the two to name.
            var message = photo.Strip?.IsUnderThePhoto() is true
                ? PhotoToolMessage.ShownWithStrip
                : PhotoToolMessage.Shown;
            var shown = new ShownHoles(framed);
            return MessageText.Format(message, shown);
        }

        var notShown = new NotShownHoles(whyNot, framed);
        return MessageText.Format(PhotoToolMessage.NotShown, notShown);
    }

    /// <summary>
    /// Why there is no photo, in our own words alone: what the Eye said of a refusal names tools and states, which the
    /// person would then read.
    /// </summary>
    public string TellFailure(PhotoFailedException failure) => failure.Why switch
    {
        PhotoFailure.Refused => MessageText.Format(MessageOf(failure.Code)),
        PhotoFailure.CutOff => MessageText.Format(PhotoToolMessage.CutOff),
        PhotoFailure.CameraBusy => MessageText.Format(PhotoToolMessage.CameraBusy),
        PhotoFailure.Gone => MessageText.Format(PhotoToolMessage.Gone),
        PhotoFailure.TimedOut => MessageText.Format(PhotoToolMessage.TimedOut),
        PhotoFailure.TooBig => MessageText.Format(PhotoToolMessage.TooBig),
        PhotoFailure.NotAPhoto => MessageText.Format(PhotoToolMessage.NotAPhoto),
        _ => MessageText.Format(PhotoToolMessage.EyeLost)
    };

    /// <summary>What somebody else said, in the frame that marks it as theirs.</summary>
    public string Frame(string said)
    {
        var source = new OutsideSource(OutsideSourceKind.ToolResult, tool);
        return new OutsideText(source, said).Framed();
    }

    /// <summary>How a refusal is told, by the code beside the Eye's words.</summary>
    private static PhotoToolMessage MessageOf(ToolRefusal? code) => code switch
    {
        ToolRefusal.StateRefused => PhotoToolMessage.NotAllowedNow,
        ToolRefusal.TooSoon => PhotoToolMessage.Resting,
        _ => PhotoToolMessage.Refused
    };
}
