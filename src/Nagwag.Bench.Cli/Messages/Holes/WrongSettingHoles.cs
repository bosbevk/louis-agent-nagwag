using LouisAgent.Abstractions.Messages;

namespace Nagwag.Bench.Cli.Messages.Holes;

/// <summary>The settings to look at, by their names alone, each on a line of its own.</summary>
public sealed record WrongSettingHoles(string Settings)
{
    /// <summary>These settings, or that nobody knows which.</summary>
    public static WrongSettingHoles Of(IReadOnlyList<string> names) => names.Count > 0
        ? new WrongSettingHoles(string.Join("\n  ", names))
        : new WrongSettingHoles(MessageText.Format(SettingUserText.UnknownSetting));
}
