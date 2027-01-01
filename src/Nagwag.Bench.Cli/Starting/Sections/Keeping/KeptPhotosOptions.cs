using Microsoft.Extensions.Configuration;

namespace Nagwag.Bench.Cli.Starting.Sections.Keeping;

/// <summary>Where the watch's photos are kept on this computer, for how long, and how much room they get.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
public sealed record KeptPhotosOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "KeptPhotos";

    /// <summary>The folder; blank means one in the person's own documents.</summary>
    public string Folder { get; init; } = "";

    /// <summary>How many days an event stays.</summary>
    public int Days { get; init; } = 7;

    /// <summary>How many gigabytes all of them may take together.</summary>
    public int Gigabytes { get; init; } = 20;

    /// <summary>
    /// Whether a photo that was checked, with no person, animal or moving vehicle on it, is put away once its event is
    /// over, and deleted a day later.
    /// </summary>
    public bool OnlyPeopleCarsAnimals { get; init; }

    /// <summary>Each setting and its range.</summary>
    private static IReadOnlyList<SettingRule<KeptPhotosOptions>> Rules =>
    [
        SettingRule<KeptPhotosOptions>.ForName(nameof(Folder)),
        SettingRule<KeptPhotosOptions>.For(nameof(Days), options => options.Days, KeptPhotosRanges.Days),
        SettingRule<KeptPhotosOptions>.For(nameof(Gigabytes), options => options.Gigabytes, KeptPhotosRanges.Gigabytes),
        SettingRule<KeptPhotosOptions>.ForSwitch(nameof(OnlyPeopleCarsAnimals))
    ];

    /// <summary>The folder in full, for a person whose own folder is this one.</summary>
    public string FindFolder(string personsFolder) => string.IsNullOrWhiteSpace(Folder)
        // Under the profile itself: Windows' own word for the documents may lead to a folder that goes to the cloud.
        ? Path.Combine(personsFolder, "Documents", "louis-agent Eye", "events")
        : Folder;

    /// <summary>The settings, at their defaults where nobody set one.</summary>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static KeptPhotosOptions ReadFrom(IConfiguration settings) =>
        SettingsSection.Read(settings, Section, Rules);
}
