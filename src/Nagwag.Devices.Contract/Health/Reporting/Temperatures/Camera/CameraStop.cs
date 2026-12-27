using System.Text.Json.Serialization;
using Nagwag.Devices.Contract.Time;

namespace Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;

/// <summary>
/// One time in which the heat allowed no photos, too hot or with nobody able to tell. It has no end while it lasts.
/// </summary>
/// <param name="BeganAtUtc">The Eye's time of day as it began.</param>
/// <param name="EndedAtUtc">
/// The Eye's time of day as it ended, or none. A clock that was set back meanwhile can put it before the beginning.
/// </param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record CameraStop(
    [property: JsonConverter(typeof(UtcTimeConverter))]
    DateTimeOffset BeganAtUtc,
    [property: JsonConverter(typeof(UtcTimeConverter))]
    DateTimeOffset? EndedAtUtc);
