using System.Text.Json.Serialization;
using Nagwag.Devices.Contract.Time;

namespace Nagwag.Devices.Contract.Lights;

/// <summary>
/// A reading of the lights together with the moment it was read, in UTC, so whoever holds it can tell how old it is.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0046-dates-are-utc.md">the framework's ADR 0046: dates are UTC</seealso>
public sealed record LightsSample(
    LightsReading Reading,
    [property: JsonConverter(typeof(UtcTimeConverter))]
    DateTimeOffset ReadAtUtc);
