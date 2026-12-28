namespace Nagwag.Bench.Cli.Messages.Eye.Holes.Counts;

/// <summary>How often both sensors fell silent, from when, which came back and which is still silent.</summary>
public sealed record FirstHeardCountHoles(string Count, string Since, string Sensor, string Other);
