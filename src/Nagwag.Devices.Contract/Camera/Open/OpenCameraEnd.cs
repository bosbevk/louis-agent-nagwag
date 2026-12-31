using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Contract.Camera.Open;

/// <summary>
/// How a hold on an open camera ended: what ended it, and what the camera module's health says of that when it was its
/// heat or a failure, or none.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record OpenCameraEnd(OpenCameraEndedBy By, PartReason? Reason = null);
