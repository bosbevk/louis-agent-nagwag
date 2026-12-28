using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Awake.Holes;
using Nagwag.Bench.Cli.Messages.Holes.Opening;
using Nagwag.Bench.Cli.Messages.Holes.Sections;
using Nagwag.Bench.Cli.Starting.Parts;
using Nagwag.Bench.Cli.Starting.Switches;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.State;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Noticing;

namespace Nagwag.Bench.Cli.Opening;

/// <summary>
/// The few lines the program says before the first question: whether it watches, what is broken or pretend, and where
/// photos go. All else it knows of the Eye goes to the log.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
public static class ChatOpening
{
    /// <summary>
    /// Why no chat opens with this Eye; none when one does. An Eye whose health couldn't be read is neither one with
    /// motors nor one without, so no tools can be chosen for it. With no address to ask at, nothing is said here, and
    /// the framework says what is wrong with the address.
    /// </summary>
    public static string? FindWhyNoStart(Uri? eye, HealthRead opening)
    {
        if (eye is null || opening.Health is not null) return null;

        var silent = new PretendPartsUnreadHoles(opening.Failure!);
        return MessageText.Format(BenchUserText.NoAnswerAtStart, silent);
    }

    /// <summary>The words for the Eye this read is of.</summary>
    /// <param name="opening">The read of the Eye's health.</param>
    /// <param name="picturesGoToClaude">Whether a picture may go to a model at all.</param>
    /// <param name="eventPhotos">Whether a photo may open by itself.</param>
    /// <param name="parts">What the Eye has.</param>
    /// <param name="model">The own name of the model a picture goes to.</param>
    /// <param name="wakes">Whether the AI is woken for what the sensors notice.</param>
    public static string Describe(HealthRead opening, bool picturesGoToClaude, EventPhotoSwitch eventPhotos,
        EyeParts parts, string model, bool wakes)
    {
        List<string?> lines = opening.Health is { } health
            ?
            [
                DescribeWatching(health, picturesGoToClaude, wakes), OpeningLine.DescribeWrong(health, parts),
                DescribeFault(health), DescribeUnreal(health)
            ]
            : [OpeningLine.Of(opening, parts)];
        // A switch nobody can read is said wherever it decides something.
        if (!wakes && !eventPhotos.IsReadable) lines.Add(FindWhyNoneOpens(eventPhotos, parts));
        if (picturesGoToClaude)
        {
            var goes = new WakingHoles(model);
            lines.Add(MessageText.Format(BenchUserText.PhotosGoTo, goes));
        }

        return string.Join('\n', lines.OfType<string>());
    }

    /// <summary>All the screen leaves out or says in short, on one line, for the log.</summary>
    public static string DescribeRest(HealthRead opening, EventPhotoSwitch eventPhotos, EyeParts parts)
    {
        string?[] said = [OpeningLine.Of(opening, parts), FindWhyNoneOpens(eventPhotos, parts)];
        return string.Join(' ', said.OfType<string>()).ReplaceLineEndings(" ");
    }

    /// <summary>That it watches, or why it doesn't: it is off, may send no picture, or won't use this camera.</summary>
    private static string DescribeWatching(HealthReply health, bool canLook, bool wakes)
    {
        var state = (wakes, canLook, health.PretendParts.Contains(DevicePart.CameraModule)) switch
        {
            (false, _, _) => BenchUserText.NotWatching,
            (_, false, _) => BenchUserText.CantLookYet,
            (_, _, false) => BenchUserText.RealCameraUnasked,
            _ => BenchUserText.Watching
        };
        return MessageText.Format(state);
    }

    /// <summary>That the Eye says it is in fault; nothing in any other state.</summary>
    private static string? DescribeFault(HealthReply health) =>
        health.State == OperatingState.Fault ? MessageText.Format(BenchUserText.InFault) : null;

    /// <summary>The pretend parts, where what the person is told of rests on one: the camera or a sensor.</summary>
    private static string? DescribeUnreal(HealthReply health)
    {
        var sees = health.PretendParts.Any(part => part is DevicePart.CameraModule or DevicePart.Radar
            or DevicePart.HeatSensor or DevicePart.ThermalSensor or DevicePart.Sonar or DevicePart.Microphones);
        return sees ? OpeningLine.DescribeParts(health) : null;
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
