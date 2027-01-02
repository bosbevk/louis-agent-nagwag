namespace Nagwag.Bench.Cli.Messages.Holes.ModelView;

/// <summary>Which tool broke down, and with what kind of fault.</summary>
public sealed record BrokenCallHoles(string Tool, string Fault);
