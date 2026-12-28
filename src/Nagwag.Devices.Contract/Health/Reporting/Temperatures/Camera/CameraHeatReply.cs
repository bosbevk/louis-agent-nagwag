namespace Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;

/// <summary>
/// What the heat lets the camera do at one moment, as it travels. Nobody works it out from the temperatures: a camera
/// that was too hot stays stopped for a while after its numbers are low again.
/// </summary>
/// <param name="Stage">What the heat leaves the camera free to do.</param>
/// <param name="Reason">Why that isn't everything: too warm, or nobody can tell. None when it is.</param>
/// <param name="LastStop">The newest stop since the Eye started, over or not; none when there was none.</param>
/// <param name="SeesTheCameraOff">
/// Whether the Eye can see if the camera is switched off. It says nothing of whether it is off: only a switch that
/// can't be read makes it false.
/// </param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record CameraHeatReply(
    WarmthStage Stage,
    PartReason? Reason,
    CameraStop? LastStop,
    bool SeesTheCameraOff);
