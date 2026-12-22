namespace Nagwag.Devices.Service.Hosting.Stopping;

/// <summary>How long the device's own stop may take once the host has stopped, from the device's settings.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record OrderlyStopOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "OrderlyStop";

    /// <summary>The key that sets how long the device's own stop may take.</summary>
    public const string DeadlineKey = $"{Section}:{nameof(Deadline)}";

    /// <summary>
    /// How long the lights' stop, the drivers' stops and the abandoned attempts are waited for, together, and no
    /// longer.
    /// </summary>
    public TimeSpan Deadline { get; init; } = TimeSpan.FromSeconds(10);
}
