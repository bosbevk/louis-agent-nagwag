namespace Nagwag.Devices.Service.Hosting.Qualification;

/// <summary>How long the start waits for each driver to prove itself, from the device's settings.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record QualificationOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "Qualification";

    /// <summary>The key that sets how long one driver's qualification may take.</summary>
    public const string DeadlineKey = $"{Section}:{nameof(Deadline)}";

    /// <summary>How long one driver's qualification may take before the start walks away from it.</summary>
    public TimeSpan Deadline { get; init; } = TimeSpan.FromSeconds(10);
}
