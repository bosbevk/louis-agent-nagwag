namespace Nagwag.Bench.Cli.Messages.Holes.Sections;

/// <summary>A setting by its name, and the two ends it may take, and never what it holds.</summary>
public sealed record SettingRangeHoles(string Key, string Least, string Most);
