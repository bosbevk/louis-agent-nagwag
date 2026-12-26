using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Guards;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Hosting.Qualification;
using Nagwag.Devices.Service.Hosting.Stopping;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.Messages.NullSettings;
using Nagwag.Devices.Service.Messages.NullSettings.Holes;
using Nagwag.Devices.Service.Messages.Start;
using Nagwag.Devices.Service.Messages.Start.Holes;
using Nagwag.Devices.Service.Presence;
using Nagwag.Devices.Service.Presence.Wiring;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.Settings.Stills;

namespace Nagwag.Devices.Service.Hosting.Composition;

/// <summary>The settings that are the service's own, and what is refused of them before anything is built.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
internal static class OwnSettings
{
    /// <summary>
    /// Every section of the service's own where a null stops the start. .NET says what a null means in its own, such as
    /// the log's, and the bench's switches say it themselves: one nobody can read is off.
    /// </summary>
    private static readonly string[] Sections =
    [
        CameraOptions.Section,
        CameraStillOptions.Section,
        CompositionOptions.Section,
        ControllerOptions.Section,
        DeviceOptions.Section,
        HealthOptions.Section,
        LightsOptions.Section,
        OrderlyStopOptions.Section,
        PresenceOptions.Section,
        PresenceWiringOptions.Section,
        QualificationOptions.Section
    ];

    /// <summary>
    /// Refuses a setting that would give the service an address, and then any in these sections that holds nothing,
    /// each in words that name its key.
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

        RefuseNulls(configuration);
    }

    /// <summary>Refuses any setting in these sections that is there but holds nothing, naming its key.</summary>
    public static void RefuseNulls(IConfiguration configuration)
    {
        if (!NullSettingGuard.TryFindNull(configuration, Sections, out var key))
            return;

        var nothing = new NullSettingHoles(key);
        throw new InvalidOperationException(MessageText.Format(NullSettingsMessage.NullSetting, nothing));
    }
}
