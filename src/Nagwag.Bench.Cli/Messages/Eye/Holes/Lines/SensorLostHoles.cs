namespace Nagwag.Bench.Cli.Messages.Eye.Holes.Lines;

/// <summary>When the chat speaks, which sensor fell silent and when, and which one still answers.</summary>
public sealed record SensorLostHoles(string At, string Sensor, string Since, string Other);
