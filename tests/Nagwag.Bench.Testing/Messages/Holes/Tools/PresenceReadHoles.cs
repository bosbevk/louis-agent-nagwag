namespace Nagwag.Bench.Testing.Messages.Holes.Tools;

/// <summary>How often the sensors were asked in a turn, and how often an answer came back.</summary>
public sealed record PresenceReadHoles(int Asked, int CameBack);
