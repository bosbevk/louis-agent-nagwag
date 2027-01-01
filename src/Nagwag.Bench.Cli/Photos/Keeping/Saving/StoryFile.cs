using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Eye;
using Nagwag.Bench.Cli.Messages.Eye.Holes.Lines;
using Nagwag.Bench.Cli.Messages.Keeping;
using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Photos.Showing;

namespace Nagwag.Bench.Cli.Photos.Keeping.Saving;

/// <summary>
/// What happened in an event, for the person to read: the lines they had in the chat, each with its time.
/// </summary>
internal static class StoryFile
{
    /// <summary>
    /// The story so far, where a line of another day than the event's first has its date. With no line of the chat it
    /// says which sensors noticed it, and there is none when no sensor did either.
    /// </summary>
    /// <param name="about">The event.</param>
    /// <param name="zone">The person's own zone.</param>
    public static string? Tell(KeptEvent about, TimeZoneInfo zone)
    {
        var began = TimeZoneInfo.ConvertTime(about.StartedAt, zone);
        string[] lines =
        [
            // A look that took longer is told late, and its line still goes where it happened.
            .. (about.Told ?? []).Where(line => !line.IsAside).OrderBy(line => line.At)
                .Select(line => $"{TellTime(line.At)}  {line.Said.ReplaceLineEndings(" ")}")
        ];
        if (lines.Length > 0) return string.Join(Environment.NewLine, [.. lines, ""]);

        return TellNoticed(about.NoticedBy, TellTime(about.StartedAt)) is { } noticed
            ? $"{noticed}{Environment.NewLine}"
            : null;

        string TellTime(DateTimeOffset at) => LocalTimes.Write(at, began, zone, "HH:mm:ss");
    }

    /// <summary>Which sensors noticed an event that the chat said nothing of; none when none did.</summary>
    private static string? TellNoticed(NoticingSensors by, string at) => by switch
    {
        NoticingSensors.None => null,
        NoticingSensors.MotionSensor => TellOne(LinkUserText.Motion, at),
        NoticingSensors.Radar => TellOne(LinkUserText.Radar, at),
        _ => TellBoth(at)
    };

    private static string TellOne(LinkUserText sensor, string at)
    {
        var noticed = new SensorAtHoles(at, MessageText.Format(sensor));
        return MessageText.Format(KeepingUserText.OnlyNoticed, noticed);
    }

    private static string TellBoth(string at)
    {
        var noticed = new AtHoles(at);
        return MessageText.Format(KeepingUserText.OnlyBothNoticed, noticed);
    }

    /// <summary>
    /// Writes it in place of the one before, and says whether it stands there now. One that can't be written costs no
    /// photo, so nothing is thrown.
    /// </summary>
    public static bool TryWrite(EventPaths paths, KeptEvent about, TimeZoneInfo zone)
    {
        if (Tell(about, zone) is not { } story) return true;

        try
        {
            var saving = paths.SavingOf(paths.Story);
            File.WriteAllText(saving, story);
            File.Move(saving, paths.Story, overwrite: true);
            return true;
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
