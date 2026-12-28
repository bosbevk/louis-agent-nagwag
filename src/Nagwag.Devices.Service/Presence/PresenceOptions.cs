using Nagwag.Devices.Contract.Ranges;

namespace Nagwag.Devices.Service.Presence;

/// <summary>How long one reading of the radar and the heat sensor may take, from the device's settings.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record PresenceOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "Presence";

    /// <summary>
    /// How long one presence reading may take before its caller is let go and the sensors marked down.
    /// </summary>
    public TimeSpan ReadDeadline { get; init; } = TimeSpan.FromSeconds(1);

    /// <summary>
    /// That time and no other for now: longer, slow reads would never prove that nobody is there, and shorter, a slow
    /// read would put both sensors out.
    /// </summary>
    public static AllowedRange<TimeSpan> ReadDeadlineRange { get; } =
        new(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));

    /// <summary>The key that sets this setting, such as Presence:ReadDeadline.</summary>
    public static string KeyOf(string setting) => $"{Section}:{setting}";
}
