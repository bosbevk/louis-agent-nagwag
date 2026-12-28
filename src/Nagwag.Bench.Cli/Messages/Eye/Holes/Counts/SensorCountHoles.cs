namespace Nagwag.Bench.Cli.Messages.Eye.Holes.Counts;

/// <summary>Which sensor, how many times and when the first was.</summary>
public sealed record SensorCountHoles(string Sensor, string Count, string Since);
