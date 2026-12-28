using System.Globalization;
using LouisAgent.Abstractions.Logging;
using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Logging;
using Nagwag.Packs.Watch.Messages.NoticeLog;
using Nagwag.Packs.Watch.Messages.NoticeLog.Holes;

namespace Nagwag.Packs.Watch.Noticing.Logging;

/// <summary>
/// Writes each notice as one line of the log, and that the listening ended by a fault. None is a warning, since a
/// warning would land on the person's screen in the middle of a chat.
/// </summary>
internal sealed class NoticeLog(ILogger log)
{
    /// <summary>ISO 8601 in UTC to the thousandth, so a line can be laid beside the Eye's own log.</summary>
    private const string Iso8601Utc = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";

    /// <summary>Writes what this notice tells.</summary>
    public void Write(Notice notice)
    {
        var (message, holes) = Describe(notice, NameOf(notice.By));
        log.Log(LogLevel.Information, message, holes);
    }

    /// <summary>Writes that nothing more is noticed, with the fault that ended it.</summary>
    public void WriteEnd(Exception fault) =>
        log.Log(LogLevel.Information, NoticeLogMessage.Ended, exception: fault);

    /// <summary>The line for this notice, and what goes into it.</summary>
    private static (NoticeLogMessage Message, object Holes) Describe(Notice notice, string by) => notice switch
    {
        Notice.Movement movement => (NoticeLogMessage.Movement, new MovementHoles(WriteTime(movement.At), by)),
        Notice.Joined joined => (NoticeLogMessage.Joined, new JoinedHoles(WriteTime(joined.MovementAt), by)),
        Notice.CantHear lost => (NoticeLogMessage.CantHear, new CantHearHoles(WriteTime(lost.Since), by)),
        Notice.HeardAgain again => (NoticeLogMessage.HeardAgain, new HeardAgainHoles(WriteTime(again.At), by)),
        Notice.Gap gap => (NoticeLogMessage.Gap, new GapHoles(WriteTime(gap.From), WriteTime(gap.To), by)),
        _ => throw new ArgumentOutOfRangeException(nameof(notice), notice, null)
    };

    /// <summary>What these sensors are called in a line.</summary>
    private static string NameOf(NoticingSensors sensors) => MessageText.Template(sensors switch
    {
        NoticingSensors.MotionSensor => NoticeLogMessage.MotionSensor,
        NoticingSensors.Radar => NoticeLogMessage.Radar,
        NoticingSensors.MotionSensor | NoticingSensors.Radar => NoticeLogMessage.BothSensors,
        _ => throw new ArgumentOutOfRangeException(nameof(sensors), sensors, null)
    });

    /// <summary>This time as every line writes it.</summary>
    private static string WriteTime(DateTimeOffset at) =>
        at.UtcDateTime.ToString(Iso8601Utc, CultureInfo.InvariantCulture);
}
