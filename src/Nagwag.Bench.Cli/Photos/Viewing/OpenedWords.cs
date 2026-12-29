using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Eye;
using Nagwag.Bench.Cli.Messages.Eye.Holes.Photos;
using Nagwag.Packs.Watch.Photos.Showing.Marked;

namespace Nagwag.Bench.Cli.Photos.Viewing;

/// <summary>What the person reads of a photo that opened, beside the photo itself.</summary>
internal static class OpenedWords
{
    /// <summary>Who and what they were told of with no mark on it, in one sentence; none when all have one.</summary>
    public static string? TellUnmarked(OpenedPhoto opened) => opened switch
    {
        { How: ShownPhoto.Shown or ShownPhoto.NotShown } => null,
        { Unmarked.Length: > 0 } =>
            MessageText.Format(TypedUserText.ThisUnmarked, new UnmarkedHoles(opened.Unmarked)),
        { How: ShownPhoto.WithNobodyMarked } => MessageText.Format(TypedUserText.NobodyMarked),
        { How: ShownPhoto.WithNoBox } => MessageText.Format(TypedUserText.NoBox),
        _ => MessageText.Format(TypedUserText.SomethingUnmarked)
    };

    /// <summary>The one line about marks that came after their photo; none when there is nothing to say.</summary>
    public static string? TellFollowed(OpenedPhoto opened)
    {
        var marked = opened.IsMarked ? MessageText.Format(TypedUserText.PhotoMarked) : null;
        string[] said = [.. new[] { marked, TellUnmarked(opened) }.OfType<string>()];
        return said.Length == 0 ? null : string.Join(' ', said);
    }
}
