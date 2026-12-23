namespace Nagwag.Bench.Cli.Messages.Holes;

/// <summary>
/// The framework's own reason why the Eye's tools can't be used. It names our settings and the hash the framework
/// worked out, and holds nothing the Eye wrote.
/// </summary>
public sealed record EyeNotReadyHoles(string Reason);
