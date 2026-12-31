using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Frames.Keeping;
using Nagwag.Devices.Service.Guards;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Hosting.Qualification;
using Nagwag.Devices.Service.Hosting.Stopping;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.Messages.NullSettings;
using Nagwag.Devices.Service.Messages.NullSettings.Holes;
using Nagwag.Devices.Service.Messages.Start;
using Nagwag.Devices.Service.Messages.Start.Holes;
using Nagwag.Devices.Service.Messages.UnknownSettings;
using Nagwag.Devices.Service.Messages.UnknownSettings.Holes;
using Nagwag.Devices.Service.Presence;
using Nagwag.Devices.Service.Presence.Driver;
using Nagwag.Devices.Service.Presence.Wiring;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.Settings.Connection;
using Nagwag.Devices.Service.Settings.Feed;
using Nagwag.Devices.Service.Settings.Logging;
using Nagwag.Devices.Service.Settings.Retries;
using Nagwag.Devices.Service.Settings.Stills;
using Nagwag.Devices.Service.Speech;

namespace Nagwag.Devices.Service.Hosting.Composition;

/// <summary>
/// The settings that are the service's own, and what is refused of them before anything is built, whether or not the
/// device has the part that would read them.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
internal static class OwnSettings
{
    /// <summary>
    /// Every section of the service's own, and the options it fills, where a null or a setting that would fill nothing
    /// stops the start. .NET's own, such as the log's, are its business, and the bench's switches say it themselves:
    /// one nobody can read is off.
    /// </summary>
    internal static IReadOnlyDictionary<string, Type> Sections { get; } =
        new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase)
        {
            [CameraOptions.Section] = typeof(CameraOptions),
            [CameraFeedOptions.Section] = typeof(CameraFeedOptions),
            [CameraStillOptions.Section] = typeof(CameraStillOptions),
            [CompositionOptions.Section] = typeof(CompositionOptions),
            [ConnectionOptions.Section] = typeof(ConnectionOptions),
            [ControllerOptions.Section] = typeof(ControllerOptions),
            [DeviceOptions.Section] = typeof(DeviceOptions),
            [HealthOptions.Section] = typeof(HealthOptions),
            [LightsOptions.Section] = typeof(LightsOptions),
            [OrderlyStopOptions.Section] = typeof(OrderlyStopOptions),
            [PhotosOptions.Section] = typeof(PhotosOptions),
            [PresenceOptions.Section] = typeof(PresenceOptions),
            [PresenceSensorsOptions.Section] = typeof(PresenceSensorsOptions),
            [PresenceWiringOptions.Section] = typeof(PresenceWiringOptions),
            [QualificationOptions.Section] = typeof(QualificationOptions),
            [RetriesOptions.Section] = typeof(RetriesOptions),
            [SpeechOptions.Section] = typeof(SpeechOptions)
        };

    /// <summary>
    /// Refuses a setting that would give the service an address, then any in these sections that holds nothing or would
    /// fill nothing, then a log queue with no room and a blank way of sitting for the camera, each naming its key.
    /// </summary>
    public static void Check(IConfiguration configuration)
    {
        // A setting can hand Kestrel an address beside the code's.
        if (LoopbackGuard.TryFindOpeningSetting(configuration, out var key))
        {
            var opening = new OpeningSettingHoles(key);
            throw new InvalidOperationException(
                MessageText.Format(DeviceServiceStartMessage.OpeningSetting, opening));
        }

        RefuseNullsAndUnknowns(configuration);

        if (UnknownSettingGuard.FindUnreadable(configuration.GetSection(LogQueue.Key), typeof(int)) is { } unreadable)
            throw new InvalidOperationException(RefusalOf(unreadable));
        if (LogQueue.FindRefusal(configuration) is { } noQueue)
            throw new InvalidOperationException(noQueue);

        // The binder reads an empty word as the first choice, upright, so one exported empty by mistake is refused.
        var mounting = configuration[CameraStillOptions.KeyOf(nameof(CameraStillOptions.Mounting))];
        if (mounting is not null && string.IsNullOrWhiteSpace(mounting))
            throw new InvalidOperationException(MessageText.Template(DeviceServiceStartMessage.MountingSettingBlank));
    }

    /// <summary>
    /// Refuses any setting in these sections that is there but holds nothing, and then any that nothing takes, that is
    /// one value where a group belongs or that can't be read, naming its key and never its value.
    /// </summary>
    public static void RefuseNullsAndUnknowns(IConfiguration configuration)
    {
        // A null is told first: its words say what to do with a key that is right.
        if (NullSettingGuard.TryFindNull(configuration, Sections.Keys, out var empty))
        {
            var nothing = new NullSettingHoles(empty);
            throw new InvalidOperationException(MessageText.Format(NullSettingsMessage.NullSetting, nothing));
        }

        if (UnknownSettingGuard.TryFindUnknown(configuration, Sections, out var found))
            throw new InvalidOperationException(RefusalOf(found));
    }

    /// <summary>The words that refuse what the guard found.</summary>
    private static string RefusalOf(UnknownSettingGuard.Finding found)
    {
        if (found.Fault == UnknownSettingGuard.Fault.ValueForAGroup)
        {
            var group = new ValueForAGroupHoles(found.Key);
            return MessageText.Format(UnknownSettingsMessage.ValueForAGroup, group);
        }

        if (found.Fault == UnknownSettingGuard.Fault.Unreadable)
        {
            var unreadable = new UnreadableSettingHoles(found.Key);
            return MessageText.Format(UnknownSettingsMessage.UnreadableSetting, unreadable);
        }

        var unknown = new UnknownSettingHoles(found.Key);
        return MessageText.Format(UnknownSettingsMessage.UnknownSetting, unknown);
    }
}
