namespace Nagwag.Devices.Service.Hosting.Composition;

/// <summary>
/// Which driver each part runs on, the pretend twin unless a setting names the real one. A word or a key it doesn't
/// know stops the composition, naming the key, and a real driver chosen never falls back to its twin.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public sealed record CompositionOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "Composition";

    /// <summary>The driver the radar and the heat sensor run on.</summary>
    public DriverSource Presence { get; init; } = DriverSource.Pretend;

    /// <summary>
    /// The choices these settings make, read strictly: a key under the section that no choice has, or a word that
    /// names no driver source, is refused by the binder in words that name the key.
    /// </summary>
    public static CompositionOptions From(IConfiguration configuration) =>
        configuration.GetSection(Section).Get<CompositionOptions>(binder => binder.ErrorOnUnknownConfiguration = true)
        ?? new CompositionOptions();
}
