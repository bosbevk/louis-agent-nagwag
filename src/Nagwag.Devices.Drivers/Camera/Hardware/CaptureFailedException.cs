using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Drivers.Camera.Hardware;

/// <summary>
/// A capture that failed, with its cause as a code and what the camera's program said, for the device's own log
/// alone. It carries no text of ours, and it knows the health its cause gives the camera module.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
public sealed class CaptureFailedException : Exception
{
    /// <summary>The cause, what the program said if anything, and the failure underneath if there was one.</summary>
    public CaptureFailedException(CameraCause cause, string? detail = null, Exception? failure = null)
        : base(null, failure)
    {
        Cause = cause;
        Detail = detail;
    }

    /// <summary>Why the capture failed.</summary>
    public CameraCause Cause { get; }

    /// <summary>What the camera's program said, for the device's own log alone.</summary>
    public string? Detail { get; }

    /// <summary>
    /// The other camera program in the way, when one was seen, for the device's own log alone, or none.
    /// </summary>
    public SeenProgram? Program { get; init; }

    /// <summary>What the camera said of its own warmth in °C before the capture failed, or none.</summary>
    public double? SensorCelsius { get; init; }

    /// <summary>
    /// Whether somebody else's program was in the way, by a look or by the camera's own word, so nothing was tried.
    /// </summary>
    public bool IsSomebodyElses => Program is not null || Cause is CameraCause.HeldElsewhere;

    /// <summary>Whether its own program ran at the camera, which was on then and may have got warm.</summary>
    public bool HadTheCamera => !IsSomebodyElses && Cause is not CameraCause.StartFailed;

    /// <summary>The camera module's health this failure gives.</summary>
    public PartReason Reason => Cause switch
    {
        CameraCause.StartFailed => PartReason.HardwareFault,
        CameraCause.ExitFailed => PartReason.HardwareFault,
        CameraCause.HeldElsewhere => PartReason.InUse,
        CameraCause.NoCameraMemory => PartReason.HardwareFault,
        CameraCause.JpegInvalid => PartReason.BadReadings,
        CameraCause.JpegOversized => PartReason.BadReadings,
        CameraCause.TimeInvalid => PartReason.BadReadings,
        CameraCause.TimedOut => PartReason.NoResponse,
        CameraCause.ReadFailed => PartReason.HardwareFault,
        CameraCause.Unreapable => PartReason.CannotClose,
        _ => throw new ArgumentOutOfRangeException(nameof(Cause), Cause, null)
    };
}
