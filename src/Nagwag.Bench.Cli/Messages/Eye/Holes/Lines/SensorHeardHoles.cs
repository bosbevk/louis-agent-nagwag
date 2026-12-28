namespace Nagwag.Bench.Cli.Messages.Eye.Holes.Lines;

/// <summary>When the chat speaks, which sensor came back and when it fell silent.</summary>
public sealed record SensorHeardHoles(string At, string Sensor, string Since);
