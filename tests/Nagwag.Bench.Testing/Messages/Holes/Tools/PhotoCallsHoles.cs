namespace Nagwag.Bench.Testing.Messages.Holes.Tools;

/// <summary>
/// How often the model had a photo shown in a turn, how often it had one read, how often it used the Eye's own picture
/// tool, and how many readings came back.
/// </summary>
public sealed record PhotoCallsHoles(int Shown, int Read, int Taken, int CameBack);
