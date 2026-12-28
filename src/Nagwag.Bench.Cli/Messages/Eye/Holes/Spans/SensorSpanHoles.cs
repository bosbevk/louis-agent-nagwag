namespace Nagwag.Bench.Cli.Messages.Eye.Holes.Spans;

/// <summary>Which sensor, how many times, when the first was and when the last.</summary>
public sealed record SensorSpanHoles(string Sensor, string Count, string Since, string Until);
