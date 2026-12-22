using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Drivers.Presence.Notes;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Messages.Presence;
using Nagwag.Devices.Service.Messages.Presence.Holes;

namespace Nagwag.Devices.Service.Presence;

/// <summary>
/// Writes each note of the presence sensor's driver on the device's log, one line in the program's own words, at its
/// level: a lockout an error, a fault a warning, and a recovery, or a stumble that is no fault yet, information.
/// </summary>
public sealed class PresenceLog(ILogger<PresenceLog> logger) : IPresenceJournal
{
    /// <summary>Writes this note, with its failure, cleaned, on the same line.</summary>
    public void Write(PresenceNote note)
    {
        var (message, level) = LineFor(note.Cause);
        var line = MessageText.Template(message);
        if (note.Failure is { } failure)
        {
            var failed = new NoteFailedHoles(line, DiagnosticText.From(failure));
            line = MessageText.Format(PresenceMessage.NoteFailed, failed);
        }

        logger.Log(level, "{Presence}", line);
    }

    /// <summary>The message and the level of each cause.</summary>
    private static (PresenceMessage Message, LogLevel Level) LineFor(PresenceCause cause) => cause switch
    {
        PresenceCause.HeatSensorLockedOut => (PresenceMessage.HeatSensorLockedOut, LogLevel.Error),
        PresenceCause.HeatSensorStuckHigh => (PresenceMessage.HeatSensorStuckHigh, LogLevel.Warning),
        PresenceCause.HeatSensorLineUnreadable => (PresenceMessage.HeatSensorLineUnreadable, LogLevel.Warning),
        PresenceCause.RadarSilent => (PresenceMessage.RadarSilent, LogLevel.Warning),
        PresenceCause.RadarFramesRefused => (PresenceMessage.RadarFramesRefused, LogLevel.Warning),
        PresenceCause.RadarNoiseDetection => (PresenceMessage.RadarNoiseDetection, LogLevel.Warning),
        PresenceCause.RadarCrossCheckFailed => (PresenceMessage.RadarCrossCheckFailed, LogLevel.Warning),
        PresenceCause.RadarLineLost => (PresenceMessage.RadarLineLost, LogLevel.Warning),
        PresenceCause.HeatSensorRecovered => (PresenceMessage.HeatSensorRecovered, LogLevel.Information),
        PresenceCause.RadarLineUnreadable => (PresenceMessage.RadarLineUnreadable, LogLevel.Information),
        PresenceCause.RadarLinkLost => (PresenceMessage.RadarLinkLost, LogLevel.Information),
        PresenceCause.RadarRecovered => (PresenceMessage.RadarRecovered, LogLevel.Information),
        _ => throw new ArgumentOutOfRangeException(nameof(cause))
    };
}
