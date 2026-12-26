using System.ComponentModel;
using LouisAgent.Abstractions.Tools;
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
    /// <summary>How the AI is told of a photo of this tool's.</summary>
    private static readonly PhotoWords Words = new(nameof(ShowPhoto));

    // The method's name is the tool's, and the AI knows it by that, so it has no Async at its end.

    /// <summary>Takes one new picture and hands it to the person's screen. It never tries again by itself.</summary>
    [Description("""
        Takes a new picture where the camera faces now and opens it on the person's own screen. Call it when they ask
        for a picture or a photo, or to be shown what the camera sees, not told. Never call it for a turn, or to find
        out where the camera faces: the Eye's own picture tool does that and opens nothing. Answers when the picture
        was taken and where the camera faced, never the picture itself.
        """)]
    [ToolEffect(ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = true)]
    public async Task<string> ShowPhoto(CancellationToken cancellationToken)
    {
        // Asked first, so the camera takes no picture that nobody could see.
        if (screen.WhyNot() is { } whyNot) return whyNot;

        try
        {
            var photo = await photographer.TakeAsync(cancellationToken);
            return Words.TellShown(photo, await screen.ShowAsync(photo, cancellationToken));
        }
        catch (PhotoFailedException failure)
        {
            return Words.TellFailure(failure);
        }
    }
}
