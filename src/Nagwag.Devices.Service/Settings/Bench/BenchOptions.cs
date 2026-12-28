namespace Nagwag.Devices.Service.Settings.Bench;

/// <summary>
/// The switches a person sets for the bench, in the device's own settings, each kept as the text it was written in, so
/// one that can't be read is told from one that says false.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record BenchOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "Bench";

    /// <summary>
    /// Whether a caller may take a picture while the camera watches, as text, on unless a person writes otherwise; null
    /// when no text stands there.
    /// </summary>
    public string? PicturesInWatching { get; init; } = bool.TrueString;

    /// <summary>
    /// The switches as these settings write them. A key under the section that no switch has is refused, naming it.
    /// </summary>
    public static BenchOptions ReadFrom(IConfiguration configuration)
    {
        var section = configuration.GetSection(Section);

        // A list or an object where the word belongs, or a value where the whole section does, a null or an empty one
        // too, doesn't take away a true another file gave, so either is read as no word at all.
        var wordHoldsMore = section.GetSection(nameof(PicturesInWatching)).GetChildren().Any();
        var sectionHasItsOwnValue = section is not ConfigurationSection own || own.TryGetValue(null, out _);
        if (wordHoldsMore || sectionHasItsOwnValue)
            return new BenchOptions { PicturesInWatching = null };

        return section.Get<BenchOptions>(binder => binder.ErrorOnUnknownConfiguration = true) ?? new BenchOptions();
    }
}
