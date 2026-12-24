using System.ComponentModel;
using LouisAgent.Abstractions.Guardrails.Frames;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Abstractions.Tools;
using Nagwag.Packs.Watch.Messages.PhotoTool;
using Nagwag.Packs.Watch.Messages.PhotoTool.Holes;
using Nagwag.Packs.Watch.Photos.Failures;

namespace Nagwag.Packs.Watch.Photos.Showing;

/// <summary>
/// The tool that takes a new picture and shows it to the person. The AI hears when it was taken and where the camera
/// faced, or why there is no photo, and never gets the picture itself.
/// </summary>
/// <remarks>
/// Facade (Gang of Four): taking, fetching, keeping and opening are one simple call, so the AI can't stop halfway or
/// be handed a link it would have to carry from one tool to the next.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
public sealed class PhotoTools(EyePhotographer photographer, IPhotoScreen screen)
{
    // The method's name is the tool's, and the AI knows it by that, so it has no Async at its end.

    /// <summary>Takes one new picture and hands it to the person's screen. It never tries again by itself.</summary>
    [Description("""
        Takes a new picture where the camera faces now and opens it on the person's own screen. Call it when they ask
        for a picture or a photo, or to see what the camera sees. Never call it for a turn, or to find out where the
        camera faces: the Eye's own picture tool does that and opens nothing. Answers when the picture was taken and
        where the camera faced, never the picture itself.
        """)]
    [ToolEffect(ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = true)]
    public async Task<string> ShowPhoto(CancellationToken cancellationToken)
    {
        // Asked first, so the camera takes no picture that nobody could see.
        if (screen.WhyNot() is { } whyNot) return whyNot;

        try
        {
            var photo = await photographer.TakeAsync(cancellationToken);
            return TellShown(photo, await screen.ShowAsync(photo, cancellationToken));
        }
        catch (PhotoFailedException failure)
        {
            return TellFailure(failure);
        }
    }

    /// <summary>What became of this photo on the person's screen, with what the Eye says of it.</summary>
    private static string TellShown(EyePhoto photo, string? whyNot)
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
    private static string TellFailure(PhotoFailedException failure) => failure.Why switch
    {
        PhotoFailure.Refused => TellRefusal(failure.Said),
        PhotoFailure.Gone => MessageText.Format(PhotoToolMessage.Gone),
        PhotoFailure.TimedOut => MessageText.Format(PhotoToolMessage.TimedOut),
        PhotoFailure.TooBig => MessageText.Format(PhotoToolMessage.TooBig),
        PhotoFailure.NotAPhoto => MessageText.Format(PhotoToolMessage.NotAPhoto),
        _ => MessageText.Format(PhotoToolMessage.EyeLost)
    };

    /// <summary>That the Eye refused or failed, with its own words after ours.</summary>
    private static string TellRefusal(string? said)
    {
        var refused = new RefusedHoles(Frame(said ?? ""));
        return MessageText.Format(PhotoToolMessage.Refused, refused);
    }

    /// <summary>What the Eye said, in the frame that marks a text as somebody else's.</summary>
    private static string Frame(string said)
    {
        var source = new OutsideSource(OutsideSourceKind.ToolResult, nameof(ShowPhoto));
        return new OutsideText(source, said).Framed();
    }
}
