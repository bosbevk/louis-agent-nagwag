using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Measuring;

namespace Nagwag.Devices.Service.Kept;

/// <summary>
/// One photo as the camera gave it for a watch, before it has a number or a strip, with what was known as it was taken.
/// </summary>
/// <param name="Frame">The photo and the moment it was taken.</param>
/// <param name="CameraCelsius">How warm the camera was, or not measured.</param>
/// <param name="Movement">The number of the movement it belongs to, or none when none is known.</param>
/// <param name="IsLightSettled">Whether the camera had settled on the light.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record KeptShot(CameraFrame Frame, Measurement CameraCelsius, long? Movement, bool IsLightSettled);
