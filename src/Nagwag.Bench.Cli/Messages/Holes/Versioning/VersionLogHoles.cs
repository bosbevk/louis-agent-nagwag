namespace Nagwag.Bench.Cli.Messages.Holes.Versioning;

/// <summary>The screen's line of the version, and the commit it was built from.</summary>
public sealed record VersionLogHoles(string Line, string Commit);
