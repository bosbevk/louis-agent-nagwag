using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Messages.Holes.Sections;
using Nagwag.Bench.Cli.Messages.Spotter;
using Nagwag.Bench.Cli.Starting.Sections;

namespace Nagwag.Bench.Cli.Starting.Spotting;

/// <summary>
/// What only a spotter's model has, from a section of our own beside <c>Llm</c>, by the profile's name, since the
/// framework's own rows are the same for every model.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record ModelSpottingOptions
{
    /// <summary>Where the settings sit in the program's configuration, each profile under its name.</summary>
    public const string Section = "ModelSpotting";

    /// <summary>The folder its model is in. Blank is the program's own.</summary>
    public string Folder { get; init; } = "";

    /// <summary>How many threads it may use.</summary>
    public int Threads { get; init; } = 4;

    /// <summary>How sure it has to be for a box.</summary>
    public double BoxScore { get; init; } = 0.3;

    /// <summary>How sure it has to be to call for a look, where it is too unsure for a box.</summary>
    public double FaintScore { get; init; } = 0.15;

    /// <summary>How much of each photo it goes through.</summary>
    public SpotterPieces Pieces { get; init; }

    /// <summary>Each setting and what it may be.</summary>
    private static IReadOnlyList<SettingRule<ModelSpottingOptions>> Rules =>
    [
        SettingRule<ModelSpottingOptions>.ForName(nameof(Folder)),
        SettingRule<ModelSpottingOptions>.For(nameof(Threads), options => options.Threads, SpotterRanges.Threads),
        SettingRule<ModelSpottingOptions>.For(nameof(BoxScore), options => options.BoxScore, SpotterRanges.BoxScore),
        SettingRule<ModelSpottingOptions>.For(nameof(FaintScore), options => options.FaintScore,
            SpotterRanges.FaintScore),
        SettingRule<ModelSpottingOptions>.ForChoice<SpotterPieces>(nameof(Pieces))
    ];

    /// <summary>The settings of this profile's model, at their defaults where nobody set one.</summary>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static ModelSpottingOptions ReadFrom(IConfiguration settings, string profile)
    {
        var section = ConfigurationPath.Combine(Section, profile);
        var read = SettingsSection.Read(settings, section, Rules);
        if (read.FaintScore >= read.BoxScore)
        {
            var faint = new SettingKeyHoles(ConfigurationPath.Combine(section, nameof(FaintScore)));
            throw new DamagedSettingsException(SpotterUserText.FaintNotLower, faint);
        }

        // Quietly, since the default may be too many for a small computer whose owner set nothing.
        var half = Math.Max(1, Environment.ProcessorCount / 2);
        return read with { Threads = Math.Min(read.Threads, half) };
    }

    /// <summary>Refuses what isn't taken, for every profile named there.</summary>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static void RequireReadable(IConfiguration settings)
    {
        foreach (var profile in settings.GetSection(Section).GetChildren())
            ReadFrom(settings, profile.Key);
    }
}
