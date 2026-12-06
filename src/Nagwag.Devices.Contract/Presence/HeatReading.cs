namespace Nagwag.Devices.Contract.Presence;

/// <summary>Whether the heat sensor felt a body's warmth.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record HeatReading(bool Detected);
