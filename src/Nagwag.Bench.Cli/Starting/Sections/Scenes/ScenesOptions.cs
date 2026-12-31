using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes.Sections;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Taking;

namespace Nagwag.Bench.Cli.Starting.Sections.Scenes;

/// <summary>What the scene of a visit is made with, whichever model gets it.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record ScenesOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "Scenes";

    /// <summary>The file with the drawing of the place; blank for none.</summary>
    public string BackgroundFile { get; init; } = "";

    private static IReadOnlyList<SettingRule<ScenesOptions>> Rules =>
        [SettingRule<ScenesOptions>.ForName(nameof(BackgroundFile))];

    /// <summary>How the Manager agent on this profile gets a scene.</summary>
    /// <exception cref="DamagedSettingsException">
    /// Something written there isn't taken, or the drawing can't be used.
    /// </exception>
    public static SceneSetup ReadFrom(IConfiguration settings, string profile)
    {
        var options = SettingsSection.Read(settings, Section, Rules);
        var setup = new SceneSetup(ModelScenes.FormsOf(settings, profile));
        if (string.IsNullOrWhiteSpace(options.BackgroundFile)) return setup;

        var name = new SettingKeyHoles(ConfigurationPath.Combine(Section, nameof(BackgroundFile)));
        return setup.OnTheDrawingIn(options.BackgroundFile.Trim()) ??
               throw new DamagedSettingsException(SettingUserText.BackgroundNotUsed, name);
    }
}
