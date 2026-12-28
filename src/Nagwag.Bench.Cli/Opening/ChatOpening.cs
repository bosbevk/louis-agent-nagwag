using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes.Sections;
using Nagwag.Bench.Cli.Starting.Parts;
using Nagwag.Bench.Cli.Starting.Switches;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Bench.Cli.Opening;

/// <summary>
/// All that the program says before the first question: which Eye the chat is with, whether a picture may go to Claude,
/// and that no photo opens by itself when that is so.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
public static class ChatOpening
{
    /// <summary>
    /// The words for the Eye this read is of. That no picture goes anywhere is usual, so isn't said, but that no photo
    /// opens by itself is, since a person who waits for one would never know.
    /// </summary>
    public static string Describe(HealthRead opening, bool picturesGoToClaude, EventPhotoSwitch eventPhotos,
        EyeParts parts)
    {
        var lines = new List<string> { OpeningLine.Of(opening, parts) };
        if (picturesGoToClaude) lines.Add(MessageText.Format(BenchUserText.PicturesGoToClaude));
        if (!eventPhotos.IsOn) lines.Add(SayWhyNoneOpens(eventPhotos));
        return string.Join('\n', lines);
    }

    /// <summary>Why no photo opens by itself: the switch is off, or it holds a word nobody can read.</summary>
    private static string SayWhyNoneOpens(EventPhotoSwitch off)
    {
        if (off.IsReadable) return MessageText.Format(BenchUserText.EventPhotosOff);

        var unread = new SettingKeyHoles(EventPhotoSwitch.Setting);
        return MessageText.Format(BenchUserText.EventPhotosUnread, unread);
    }
}
