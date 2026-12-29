namespace Nagwag.Bench.Cli.Versioning;

/// <summary>What a program knows of its own build.</summary>
/// <param name="Number">How many commits it was built with; none when the publish command gave none.</param>
/// <param name="Commit">The short name of the last of them; none when nobody could say.</param>
/// <param name="HasChanges">Whether files not committed went into it.</param>
/// <param name="BuiltAt">When it was built, in UTC; none when nobody could read it.</param>
internal sealed record BuildStamp(int? Number, string? Commit, bool HasChanges, DateTimeOffset? BuiltAt);
