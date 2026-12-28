using LouisAgent.Abstractions.Guardrails.Frames;
using LouisAgent.Abstractions.Messages;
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
        var framed = Frame(photo.Said);
        if (whyNot is null)
        {
            var shown = new ShownHoles(framed);
            return MessageText.Format(PhotoToolMessage.Shown, shown);
        }

        var notShown = new NotShownHoles(whyNot, framed);
        return MessageText.Format(PhotoToolMessage.NotShown, notShown);
    }

    /// <summary>Why there is no photo. Only a refusal passes on what the Eye said.</summary>
    public string TellFailure(PhotoFailedException failure) => failure.Why switch
    {
        PhotoFailure.Refused => TellRefusal(failure.Said),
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

    /// <summary>That the Eye refused or failed, with its own words after ours.</summary>
    private string TellRefusal(string? said)
    {
        var refused = new RefusedHoles(Frame(said ?? ""));
        return MessageText.Format(PhotoToolMessage.Refused, refused);
    }
}
