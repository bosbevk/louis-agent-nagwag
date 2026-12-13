using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Drivers.InfraredLights.Notes;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Messages.Lights;
using Nagwag.Devices.Service.Messages.Lights.Holes;

namespace Nagwag.Devices.Service.Lights;

/// <summary>
/// Writes each note of the lights' protection on the device's log, one line in the program's own words, at its level:
/// a lockout an error, a trip, a hold or a recommissioning that didn't hold a warning, and the rest information.
/// </summary>
public sealed class ProtectionLog(ILogger<ProtectionLog> logger) : IProtectionJournal
{
    /// <summary>Writes this note, with its failure, cleaned, on the same line.</summary>
    public void Write(ProtectionNote note)
    {
        var (message, level) = LineFor(note.Cause);
        var line = MessageText.Template(message);
        if (note.Failure is { } failure)
        {
            var failed = new NoteFailedHoles(line, DiagnosticText.From(failure));
            line = MessageText.Format(LightsMessage.NoteFailed, failed);
        }

        logger.Log(level, "{Lights}", line);
    }

    /// <summary>The message and the level of each cause.</summary>
    private static (LightsMessage Message, LogLevel Level) LineFor(ProtectionCause cause) => cause switch
    {
        ProtectionCause.HistoryUnreadable => (LightsMessage.HistoryUnreadable, LogLevel.Error),
        ProtectionCause.InterruptedSession => (LightsMessage.InterruptedSession, LogLevel.Error),
        ProtectionCause.RepeatedOverCurrent => (LightsMessage.RepeatedOverCurrent, LogLevel.Error),
        ProtectionCause.RepeatedHeat => (LightsMessage.RepeatedHeat, LogLevel.Error),
        ProtectionCause.SaveFailed => (LightsMessage.SaveFailed, LogLevel.Error),
        ProtectionCause.RecommissioningUnconfirmed => (LightsMessage.RecommissioningUnconfirmed, LogLevel.Error),
        ProtectionCause.OverCurrentTrip => (LightsMessage.OverCurrentTrip, LogLevel.Warning),
        ProtectionCause.HeatTrip => (LightsMessage.HeatTrip, LogLevel.Warning),
        ProtectionCause.CoolingInterrupted => (LightsMessage.CoolingInterrupted, LogLevel.Warning),
        ProtectionCause.AmbientHold => (LightsMessage.AmbientHold, LogLevel.Warning),
        ProtectionCause.Exposure => (LightsMessage.Exposure, LogLevel.Warning),
        ProtectionCause.LitWhileOff => (LightsMessage.LitWhileOff, LogLevel.Error),
        ProtectionCause.MonitoringLost => (LightsMessage.MonitoringLost, LogLevel.Warning),
        ProtectionCause.CurrentUnmeasured => (LightsMessage.CurrentUnmeasured, LogLevel.Warning),
        ProtectionCause.InhibitFailed => (LightsMessage.InhibitFailed, LogLevel.Error),
        ProtectionCause.Installed => (LightsMessage.Installed, LogLevel.Information),
        ProtectionCause.Recommissioned => (LightsMessage.Recommissioned, LogLevel.Information),
        ProtectionCause.RecommissioningFailed => (LightsMessage.RecommissioningFailed, LogLevel.Warning),
        ProtectionCause.RecommissioningUncertain => (LightsMessage.RecommissioningUncertain, LogLevel.Warning),
        _ => throw new ArgumentOutOfRangeException(nameof(cause))
    };
}
