using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;

namespace Nagwag.Devices.Service.Camera.Watching;

/// <summary>
/// What comes before any watch, as it stands at this moment. A watch reads both and changes neither.
/// </summary>
/// <param name="Heat">
/// What the heat leaves the camera free to do, with the reason it gives, or none when nobody can tell.
/// </param>
/// <param name="IsAllowedByState">Whether the state the Eye is in allows a photo, by the gate's own word.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record WatchConditions(CameraHeatReply? Heat, bool IsAllowedByState);
