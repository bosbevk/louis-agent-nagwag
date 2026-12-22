using Microsoft.Extensions.Options;

namespace Nagwag.Devices.Service.Presence.Wiring;

/// <summary>
/// Where the real presence sensors are wired on the board: the pin of the heat sensor, the pin of the radar's output
/// line, and the serial port the radar talks on.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record PresenceWiringOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "PresenceWiring";

    /// <summary>The board's pin the heat sensor's output is wired to.</summary>
    public int HeatSensorPin { get; init; } = 23;

    /// <summary>The board's pin the radar's output line is wired to.</summary>
    public int RadarOutPin { get; init; } = 24;

    /// <summary>The serial port the radar is wired to.</summary>
    public string RadarPortName { get; init; } = "/dev/serial0";

    /// <summary>
    /// Adds these settings to a program, bound from their section strictly: a key under it that no setting has stops
    /// the start instead of being dropped, so a misspelt pin can't leave the default in force unseen.
    /// </summary>
    public static OptionsBuilder<PresenceWiringOptions> AddTo(IServiceCollection services) =>
        services.AddOptions<PresenceWiringOptions>()
            .BindConfiguration(Section, binder => binder.ErrorOnUnknownConfiguration = true);
}
