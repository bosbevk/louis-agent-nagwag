namespace Nagwag.Bench.Cli.Messages.Holes.Sections;

/// <summary>
/// A setting by its name that is too small for what another one asks of it, and the least it has to be, and never what
/// either holds.
/// </summary>
public sealed record SettingRoomHoles(string Key, string Other, string Least);
