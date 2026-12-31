using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Awake.Holes;
using Nagwag.Bench.Cli.Messages.Holes.Models;
using Nagwag.Bench.Cli.Messages.Holes.Opening;
using Nagwag.Bench.Cli.Messages.Holes.Reaching;
using Nagwag.Bench.Cli.Messages.Holes.Sections;
using Nagwag.Bench.Cli.Reaching;
using Nagwag.Bench.Cli.Starting.Models;
using Nagwag.Bench.Cli.Starting.Parts;
using Nagwag.Bench.Cli.Starting.Sections.Reaching;
using Nagwag.Bench.Cli.Starting.Switches;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.State;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Reading;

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

        return MessageText.Format(opening.IsSilence ? BenchUserText.EyeNotOn : BenchUserText.EyeNotUnderstood);
    }

    /// <summary>Why no chat opens when no line to the Eye can be had, with what to do about it.</summary>
    internal static string DescribeDeadLine(LineOutcome line, EyeLineOptions to)
    {
        var login = new EyeLoginHoles(to.Account, to.Host);
        return line switch
        {
            LineOutcome.NoSsh => MessageText.Format(BenchUserText.LineNoSsh),
            LineOutcome.KeyRefused => MessageText.Format(BenchUserText.LineKeyRefused, login),
            LineOutcome.HostKeyUnknown => MessageText.Format(BenchUserText.LineHostKeyUnknown, login),
            _ => MessageText.Format(BenchUserText.LinePortTaken)
        };
    }

    /// <summary>The words for the Eye this read is of.</summary>
    /// <param name="opening">The read of the Eye's health.</param>
    /// <param name="picturesGoToTheAi">Whether a picture may go to a model at all.</param>
    /// <param name="eventPhotos">Whether a photo may open by itself.</param>
    /// <param name="parts">What the Eye has.</param>
    /// <param name="models">
    /// The two agents' models: where the one that looks runs, whether it sees, and whether each has a known price.
    /// </param>
    /// <param name="wakes">Whether the settings have the AI woken for what the sensors notice.</param>
    /// <param name="isPlain">Whether the screen has no colour, on which a line of its own waits for Enter.</param>
    /// <param name="oldLimits">The settings still written that no longer limit what the AI may cost.</param>
    public static string Describe(HealthRead opening, bool picturesGoToTheAi, EventPhotoSwitch eventPhotos,
        EyeParts parts, AgentModels models, bool wakes, bool isPlain = false, params IReadOnlyList<string> oldLimits)
    {
        var model = models.Looking;
        var sensors = WorkingSensors.Of(opening, parts);
        var first = FindFirstLine(picturesGoToTheAi, wakes, sensors.CanNotice, model);
        List<string?> lines = opening.Health is { } health
            ?
            [
                MessageText.Format(first, new ModelHoles(model.Name)),
                OpeningLine.DescribeWrong(health, parts), DescribeFault(health), DescribeUnreal(health),
                DescribePretendSensor(sensors)
            ]
            : [OpeningLine.Of(opening, parts)];
        // A switch nobody can read is said wherever it decides something.
        if (!wakes && !eventPhotos.IsReadable)
            lines.Add(FindWhyNoneOpens(eventPhotos, parts));
        // The first line may have said already that the model can't see.
        if (picturesGoToTheAi && first != BenchUserText.CantSee) lines.AddRange(DescribePictures(models));
        if (models.IsStayOverruled) lines.Add(MessageText.Format(BenchUserText.PhotosNoLongerStay));
        lines.AddRange(models.FindUnpriced(looks: picturesGoToTheAi && model.Sight != PictureSight.No)
            .Select(name => MessageText.Format(BenchUserText.PriceUnknown, new ModelHoles(name))));
        // Whoever wrote one counts on it, so this is for the screen and not for the log.
        if (oldLimits.Count > 0)
        {
            var old = new OldLimitsHoles(string.Join(", ", oldLimits));
            lines.Add(MessageText.Format(BenchUserText.OldLimits, old));
        }

        // Lines of its own come only from sensors.
        if (isPlain && parts.Sensors is not NoticingSensors.None)
            lines.Add(MessageText.Format(BenchUserText.LinesWaitForEnter));

        return string.Join('\n', lines.OfType<string>());
    }

    /// <summary>
    /// The first line: that it watches, or why it doesn't. A model that can't see is said before whatever the person
    /// could switch on.
    /// </summary>
    private static BenchUserText FindFirstLine(bool picturesGoToTheAi, bool wakes, bool canNotice, ChosenModel model)
    {
        if (!wakes) return BenchUserText.NotWatching;
        return model.Sight == PictureSight.No
            ? BenchUserText.CantSee
            : FindWatching(picturesGoToTheAi, wakes, canNotice);
    }

    /// <summary>Where a photo goes and how far the model is known to see, or that none goes to it.</summary>
    private static IReadOnlyList<string> DescribePictures(AgentModels models)
    {
        var model = models.Looking;
        if (model.Sight == PictureSight.No)
        {
            var blind = new ModelHoles(model.Name);
            return [MessageText.Format(ModelUserText.NoneGoes, blind)];
        }

        var goes = models.KeepsPhotosHere
            ? MessageText.Format(BenchUserText.PhotosStay)
            : MessageText.Format(BenchUserText.PhotosGoTo, new WakingHoles(model.Name, model.Where));
        return
        [
            goes,
            .. model.Sight == PictureSight.Untried ? [MessageText.Format(ModelUserText.SightUntried)] : (string[])[],
            .. model.GivesPlaces ? (string[])[] : [MessageText.Format(ModelUserText.CantPoint)]
        ];
    }

    /// <summary>All the screen leaves out or says in short, on one line, for the log.</summary>
    public static string DescribeRest(HealthRead opening, EventPhotoSwitch eventPhotos, EyeParts parts,
        bool hasOldName = false)
    {
        string?[] said =
        [
            OpeningLine.Of(opening, parts), FindWhyNoneOpens(eventPhotos, parts),
            hasOldName ? MessageText.Format(BenchUserText.OldPictureName) : null
        ];
        return string.Join(' ', said.OfType<string>()).ReplaceLineEndings(" ");
    }

    /// <summary>
    /// That it watches, or why it doesn't: it is off, may send no picture, or has no sensor that could notice anybody.
    /// </summary>
    internal static BenchUserText FindWatching(bool canLook, bool wakes, bool canNotice = true) =>
        (wakes, canLook, canNotice) switch
        {
            (false, _, _) => BenchUserText.NotWatching,
            (_, false, _) => BenchUserText.CantLookYet,
            (_, _, false) => BenchUserText.CantNotice,
            _ => BenchUserText.Watching
        };

    /// <summary>Which one sensor is pretend beside a real camera; none when neither is.</summary>
    private static string? DescribePretendSensor(WorkingSensors sensors)
    {
        if (sensors.Pretend is not { } pretend) return null;

        var named = pretend == DevicePart.Radar ? BenchUserText.RadarPart : BenchUserText.MotionSensorPart;
        var sensor = new PretendSensorHoles(MessageText.Format(named));
        return MessageText.Format(BenchUserText.PretendSensor, sensor);
    }

    /// <summary>That the Eye says it is in fault; nothing in any other state.</summary>
    private static string? DescribeFault(HealthReply health) =>
        health.State == OperatingState.Fault ? MessageText.Format(BenchUserText.InFault) : null;

    /// <summary>
    /// That the Eye is a pretend one, when its camera is. Which other parts are pretend is left to the log.
    /// </summary>
    private static string? DescribeUnreal(HealthReply health) =>
        health.PretendParts.Contains(DevicePart.CameraModule)
            ? MessageText.Format(BenchUserText.PretendEye)
            : null;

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
