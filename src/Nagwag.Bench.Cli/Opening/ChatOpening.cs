using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Awake;
using Nagwag.Bench.Cli.Messages.Awake.Holes;
using Nagwag.Bench.Cli.Messages.Holes.Sections;
using Nagwag.Bench.Cli.Starting.Parts;
using Nagwag.Bench.Cli.Starting.Switches;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Noticing;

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
    /// <param name="opening">The read of the Eye's health.</param>
    /// <param name="picturesGoToClaude">Whether a picture may go to a model at all.</param>
    /// <param name="eventPhotos">Whether a photo may open by itself.</param>
    /// <param name="parts">What the Eye has.</param>
    /// <param name="waking">
    /// The model that is woken for what the sensors notice, and how often at most; none when none is. Then no photo
    /// opens by itself, and nobody waits for one: it says what it saw and offers the photo.
    /// </param>
    public static string Describe(HealthRead opening, bool picturesGoToClaude, EventPhotoSwitch eventPhotos,
        EyeParts parts, WakingHoles? waking = null)
    {
        var lines = new List<string> { OpeningLine.Of(opening, parts) };
        if (picturesGoToClaude) lines.Add(MessageText.Format(BenchUserText.PicturesGoToClaude));
        if (waking is not null) lines.Add(DescribeWaking(waking, picturesGoToClaude));
        else if (FindWhyNoneOpens(eventPhotos, parts) is { } why) lines.Add(why);
        return string.Join('\n', lines);
    }

    /// <summary>Which model is woken, and whether it gets a picture then.</summary>
    private static string DescribeWaking(WakingHoles waking, bool canLook)
    {
        if (canLook) return MessageText.Format(AwakeUserText.Wakes, waking);

        var blind = new BlindWakingHoles(waking.Model);
        return MessageText.Format(AwakeUserText.WakesWithoutLooking, blind);
    }

    /// <summary>
    /// Why no photo opens by itself: the switch is off or holds a word nobody can read, or one of the two sensors that
    /// have to notice the same movement isn't there. None when they do open.
    /// </summary>
    private static string? FindWhyNoneOpens(EventPhotoSwitch photos, EyeParts parts)
    {
        if (photos.IsOn)
        {
            return parts.Sensors is (NoticingSensors.MotionSensor | NoticingSensors.Radar)
                ? null
                : MessageText.Format(BenchUserText.EventPhotosTakeBothSensors);
        }

        if (photos.IsReadable) return MessageText.Format(BenchUserText.EventPhotosOff);

        var unread = new SettingKeyHoles(EventPhotoSwitch.Setting);
        return MessageText.Format(BenchUserText.EventPhotosUnread, unread);
    }
}
