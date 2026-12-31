namespace Nagwag.Bench.Cli.Messages.Keeping.Holes;

/// <summary>Where the watch's photos are kept, how long, in words, and how much room they may take.</summary>
public sealed record KeptInHoles(string Folder, string Days, int Gigabytes);
