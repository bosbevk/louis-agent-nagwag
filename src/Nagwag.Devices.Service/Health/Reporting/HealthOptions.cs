using Nagwag.Devices.Contract.Ranges;

namespace Nagwag.Devices.Service.Health.Reporting;

/// <summary>
/// How often the device checks its parts again on its own, and how long one driver's check may take, from its
/// settings.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record HealthOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "Health";

    /// <summary>How long the device waits between one check of every part and the next.</summary>
    public TimeSpan RefreshPeriod { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// How long that may be: never more than thirty seconds, since a sensor that mended would be left out for longer.
    /// </summary>
    public static AllowedRange<TimeSpan> RefreshPeriodRange { get; } =
        new(TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(30));

    /// <summary>How long one driver's health check may take before the device stops waiting for it.</summary>
    public TimeSpan CheckDeadline { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// That time and no other for now: shorter, a slow check would leave good sensors out, and longer, one that hangs
    /// would hold up the word on the others.
    /// </summary>
    public static AllowedRange<TimeSpan> CheckDeadlineRange { get; } =
        new(TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(5));

    /// <summary>The key that sets this setting, such as Health:RefreshPeriod.</summary>
    public static string KeyOf(string setting) => $"{Section}:{setting}";
}
