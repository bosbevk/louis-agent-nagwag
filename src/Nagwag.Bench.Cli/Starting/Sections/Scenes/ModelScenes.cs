using LouisAgent.Choices;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes.Sections;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Taking;

namespace Nagwag.Bench.Cli.Starting.Sections.Scenes;

/// <summary>
/// In which forms each model gets the scene of a visit as the Manager agent, by its profile's name, since one model
/// reads another form better than the next.
/// </summary>
internal static class ModelScenes
{
    /// <summary>The section that holds it.</summary>
    public const string Section = "ModelScenes";

    private const string Forms = "Forms";

    /// <summary>The forms this profile's model gets, in their order; the usual one when it names none.</summary>
    /// <exception cref="DamagedSettingsException">
    /// The list is empty, or a word in it is unknown or there twice.
    /// </exception>
    public static IReadOnlyList<SceneForm> FormsOf(IConfiguration settings, string profile)
    {
        var name = ConfigurationPath.Combine(Section, profile, Forms);
        if (!IsWritten(settings, profile)) return SceneSetup.Default.Forms;

        var section = settings.GetSection(name);
        List<SceneForm> forms = [];
        foreach (var word in section.GetChildren())
        {
            var isRead = SettingChoice.TryParse(word.Value, out SceneForm? read);
            if (!isRead || read is not { } form || word.GetChildren().Any() || forms.Contains(form))
                throw Unread(name);
            forms.Add(form);
        }

        return forms.Count > 0 && string.IsNullOrEmpty(section.Value) ? forms : throw Unread(name);
    }

    /// <summary>Checks every profile's forms, not only those of the profile the chat runs on.</summary>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static void RequireReadable(IConfiguration settings)
    {
        foreach (var profile in settings.GetSection(Section).GetChildren())
        {
            SettingsSection.RequireGroups(settings, profile.Path, Forms);
            FormsOf(settings, profile.Key);
            RequireOneList(settings, ConfigurationPath.Combine(profile.Path, Forms));
        }
    }

    /// <summary>
    /// .NET lays the lists of two places over each other entry by entry, so forms nobody asked for could stay.
    /// </summary>
    private static void RequireOneList(IConfiguration settings, string name)
    {
        if (settings is not IConfigurationRoot root) return;

        var lengths = root.Providers.Select(place => place.GetChildKeys([], name).Distinct().Count())
            .Where(length => length > 0).ToList();
        if (lengths.Count > 0 && lengths[^1] < lengths.Max())
            throw new DamagedSettingsException(SettingUserText.SceneFormsLeftOver, new SettingKeyHoles(name));
    }

    /// <summary>Whether the list stands there at all, an empty one too.</summary>
    private static bool IsWritten(IConfiguration settings, string profile) =>
        settings.GetSection(ConfigurationPath.Combine(Section, profile)).GetChildren()
            .Any(setting => setting.Key.Equals(Forms, StringComparison.OrdinalIgnoreCase));

    private static DamagedSettingsException Unread(string name) =>
        new(SettingUserText.SceneFormsUnread, new SettingKeyHoles(name));
}
