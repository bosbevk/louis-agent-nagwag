using System.Globalization;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Service.Camera.Openings;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.Messages.Camera.Holes.Notes;
using Nagwag.Devices.Service.Messages.Camera.Holes.Programs;

namespace Nagwag.Devices.Service.Camera;

/// <summary>
/// Writes each note of the camera's driver on the device's log, one line in the program's own words, at its level: a
/// child that may still hold the camera an error, as a camera that stays on is, a camera proved again and an opening
/// information, and the rest a warning.
/// </summary>
public sealed class CameraLog(ILogger<CameraLog> logger) : ICameraJournal
{
    /// <summary>Writes this note, with what came with its failure, cleaned, on the same line.</summary>
    public void Write(CameraNote note)
    {
        // Somebody else's program is told in its own line, whether a look or a still met it, and by nothing more.
        if (note.Failure is { Program: { } program } met)
        {
            WriteProgram(program, met.Cause);
            return;
        }

        var (message, level) = LineFor(note);
        var line = TextOf(message, note);
        var error = WhatCameWith(note.Failure);
        if (error.Length > 0)
        {
            var failed = new NoteFailedHoles(line, error);
            line = MessageText.Format(CameraMessage.NoteFailed, failed);
        }

        logger.Log(level, "{Camera}", line);
    }

    /// <summary>
    /// Writes one line for somebody else's program, its name cleaned and cut short: an error for one that can't end any
    /// more, which only a restart of the board clears, and a warning for one that uses the camera.
    /// </summary>
    private void WriteProgram(SeenProgram program, CameraCause cause)
    {
        var name = DiagnosticText.NameOnOneLine(program.Name);
        if (cause is CameraCause.Unreapable)
        {
            var stuck = new ProgramWontEndHoles(name, program.Id);
            WriteOnOneLine(LogLevel.Error, MessageText.Format(CameraMessage.ProgramWontEnd, stuck));
            return;
        }

        var there = new ProgramHoldsCameraHoles(name, program.Id, InWords(program.FirstBytes),
            InWords(program.LastBytes));
        WriteOnOneLine(LogLevel.Warning, MessageText.Format(CameraMessage.ProgramHoldsCamera, there));
    }

    /// <summary>
    /// Writes a text that holds somebody else's words with nothing in it that starts a line, our own wraps included, so
    /// whatever starts a line in the log is ours.
    /// </summary>
    private void WriteOnOneLine(LogLevel level, string text) =>
        logger.Log(level, "{Camera}", text.ReplaceLineEndings(" "));

    /// <summary>How much memory a look found, as a number of bytes, or that nobody knows.</summary>
    private static string InWords(long? bytes) =>
        bytes?.ToString(CultureInfo.InvariantCulture) ?? MessageText.Template(CameraMessage.MemoryUnknown);

    /// <summary>
    /// The message in words, with the times of an opening, the sensor's time or the cause of a loss in it.
    /// </summary>
    private static string TextOf(CameraMessage message, CameraNote note)
    {
        if (message is CameraMessage.SensorTimeOutsideCall && note.SensorTimeUtc is { } sensorTime)
        {
            var outside = SensorTimeOutsideCallHoles.Of(sensorTime);
            return MessageText.Format(message, outside);
        }

        if (note.Opening is { } opening) return OpeningLine.Tell(opening);

        if (message is CameraMessage.CameraLost && note.Failure is { } failure)
        {
            var lost = new CameraLostHoles(failure.Cause.Wire());
            return MessageText.Format(message, lost);
        }

        return MessageText.Template(message);
    }

    /// <summary>
    /// The end of what the camera's program said, or the failure underneath when it said nothing, cleaned.
    /// </summary>
    private static string WhatCameWith(CaptureFailedException? failure)
    {
        var said = DiagnosticText.FromEnd(failure?.Detail);
        return said.Length == 0 && failure?.InnerException is { } underneath ? DiagnosticText.From(underneath) : said;
    }

    /// <summary>The message and the level of each finding, a failed still's by its cause.</summary>
    private static (CameraMessage Message, LogLevel Level) LineFor(CameraNote note) => note.Finding switch
    {
        CameraFinding.StillFailed => LineFor(note.Failure?.Cause),
        CameraFinding.ModuleProvedAgain => (CameraMessage.ModuleProvedAgain, LogLevel.Information),
        CameraFinding.ChildOutlivedStop => (CameraMessage.ChildOutlivedStop, LogLevel.Error),
        CameraFinding.SensorTimeMissing => (CameraMessage.SensorTimeMissing, LogLevel.Warning),
        CameraFinding.SensorTimeOutsideCall => (CameraMessage.SensorTimeOutsideCall, LogLevel.Warning),
        CameraFinding.CameraLost when note.Failure?.Cause is CameraCause.Unreapable =>
            (CameraMessage.CameraLost, LogLevel.Error),
        CameraFinding.CameraLost => (CameraMessage.CameraLost, LogLevel.Warning),
        CameraFinding.StaysOn => (CameraMessage.CameraStaysOn, LogLevel.Error),
        CameraFinding.AnotherProgram => (CameraMessage.CameraHeldElsewhere, LogLevel.Warning),
        CameraFinding.CoolingPhotoTaken => (CameraMessage.CoolingPhotoTaken, LogLevel.Information),
        CameraFinding.RoundBroke => (CameraMessage.RoundBroke, LogLevel.Warning),
        CameraFinding.Opened => (CameraMessage.CameraOpened, LogLevel.Information),
        _ => throw new ArgumentOutOfRangeException(nameof(note))
    };

    /// <summary>The message and the level of each cause a still fails for, and of a still that named none.</summary>
    private static (CameraMessage Message, LogLevel Level) LineFor(CameraCause? cause) => cause switch
    {
        null => (CameraMessage.StillFailed, LogLevel.Warning),
        CameraCause.StartFailed => (CameraMessage.StillStartFailed, LogLevel.Warning),
        CameraCause.ExitFailed => (CameraMessage.StillExitFailed, LogLevel.Warning),
        CameraCause.NoCameraMemory => (CameraMessage.StillNoMemory, LogLevel.Warning),
        CameraCause.HeldElsewhere => (CameraMessage.CameraHeldElsewhere, LogLevel.Warning),
        CameraCause.JpegInvalid => (CameraMessage.StillNotWhole, LogLevel.Warning),
        CameraCause.JpegOversized => (CameraMessage.StillOversized, LogLevel.Warning),
        CameraCause.TimeInvalid => (CameraMessage.StillTimeInvalid, LogLevel.Warning),
        CameraCause.TimedOut => (CameraMessage.StillTimedOut, LogLevel.Warning),
        CameraCause.ReadFailed => (CameraMessage.StillReadFailed, LogLevel.Warning),
        CameraCause.Unreapable => (CameraMessage.StillUnreapable, LogLevel.Error),
        _ => throw new ArgumentOutOfRangeException(nameof(cause))
    };
}
