using Microsoft.Extensions.Configuration;
using Nagwag.Packs.Watch.Movements;

namespace Nagwag.Bench.Cli.Starting.Sections;

/// <summary>
/// How often a photo may open by itself, and how long the chat looks for the event the Eye opens for a movement.
/// Whether one opens at all is a switch of its own.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record EventPhotosOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "EventPhotos";

    /// <summary>The least time from the end of one photo to the movement that may bring the next.</summary>
    public TimeSpan Between { get; init; } = EventPhotoLimits.Default.Between;

    /// <summary>How long to wait before looking again whether the Eye has opened its event.</summary>
    public TimeSpan LookEvery { get; init; } = EventPhotoLimits.Default.LookEvery;

    /// <summary>How long after a movement to go on looking for its event.</summary>
    public TimeSpan LookFor { get; init; } = EventPhotoLimits.Default.LookFor;

    /// <summary>Each setting and its range.</summary>
    private static IReadOnlyList<SettingRule<EventPhotosOptions>> Rules =>
    [
        SettingRule<EventPhotosOptions>.For(nameof(Between), options => options.Between,
            EventPhotoLimits.BetweenRange),
        SettingRule<EventPhotosOptions>.For(nameof(LookEvery), options => options.LookEvery,
            EventPhotoLimits.LookEveryRange),
        SettingRule<EventPhotosOptions>.For(nameof(LookFor), options => options.LookFor,
            EventPhotoLimits.LookForRange)
    ];

    /// <summary>The settings, at their defaults where nobody set one.</summary>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static EventPhotosOptions ReadFrom(IConfiguration settings) =>
        SettingsSection.Read(settings, Section, Rules);

    /// <summary>The limits the pack's photos by themselves keep to; those nobody can set stay as they are.</summary>
    public EventPhotoLimits ToLimits() => EventPhotoLimits.Default with
    {
        Between = Between,
        LookEvery = LookEvery,
        LookFor = LookFor
    };
}
