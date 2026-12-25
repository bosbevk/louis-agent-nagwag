namespace Nagwag.Bench.Testing.Messages.Holes.Tools;

/// <summary>
/// How often the model had a photo shown in a turn, how often it had one read, and how often it used the Eye's own
/// picture tool.
/// </summary>
public sealed record PhotoCallsHoles(int Shown, int Read, int Taken);
