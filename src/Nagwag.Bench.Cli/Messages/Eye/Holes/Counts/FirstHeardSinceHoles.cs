namespace Nagwag.Bench.Cli.Messages.Eye.Holes.Counts;

/// <summary>When both sensors fell silent, which came back and which is still silent.</summary>
public sealed record FirstHeardSinceHoles(string Since, string Sensor, string Other);
