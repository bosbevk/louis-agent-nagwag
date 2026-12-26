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
    /// Whether a caller may take a picture while the camera watches, as text; null when no text stands there.
    /// </summary>
    public string? PicturesInWatching { get; init; } = bool.FalseString;

    /// <summary>
    /// The switches as these settings write them. A key under the section that no switch has is refused, naming it.
    /// </summary>
    public static BenchOptions From(IConfiguration configuration)
    {
        var section = configuration.GetSection(Section);

        // A list or an object where the word belongs, or one value where the whole section does, doesn't take away a
        // word another file gave, so a true there would still count. Either is read as no word at all instead.
        var wordHoldsMore = section.GetSection(nameof(PicturesInWatching)).GetChildren().Any();
        var sectionIsAValue = section.Value is not null;
        if (wordHoldsMore || sectionIsAValue)
            return new BenchOptions { PicturesInWatching = null };

        return section.Get<BenchOptions>(binder => binder.ErrorOnUnknownConfiguration = true) ?? new BenchOptions();
    }
}
