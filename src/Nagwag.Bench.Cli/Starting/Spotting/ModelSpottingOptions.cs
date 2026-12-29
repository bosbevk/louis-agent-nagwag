using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Messages.Holes.Sections;
using Nagwag.Bench.Cli.Messages.Spotter;
using Nagwag.Bench.Cli.Starting.Sections;
using Nagwag.Spotter.RfDetr;
using Nagwag.Spotter.RfDetr.Faint;
using Nagwag.Spotter.RfDetr.Pieces;
using Rule = Nagwag.Bench.Cli.Starting.Sections.SettingRule<
    Nagwag.Bench.Cli.Starting.Spotting.ModelSpottingOptions>;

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

    /// <summary>The folder its model is in, by its whole path. Blank is the program's own.</summary>
    public string Folder { get; init; } = "";

    /// <summary>The longest its start may take. After that the chat goes on without it.</summary>
    public TimeSpan StartTime { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>How many threads it may use.</summary>
    public int Threads { get; init; } = 4;

    /// <summary>How sure it has to be for a box.</summary>
    public double BoxScore { get; init; } = 0.3;

    /// <summary>How sure it has to be to call for a look, where it is too unsure for a box.</summary>
    public double FaintScore { get; init; } = 0.15;

    /// <summary>How much of each photo it goes through.</summary>
    public SpotterPieces Pieces { get; init; }

    /// <summary>How near a piece's side a box counts as cut by it, as a share of the piece's width.</summary>
    public double CutEdge { get; init; } = 0.01;

    /// <summary>The share of a cut box that another has to cover more than, before the cut one goes.</summary>
    public double CutCovered { get; init; } = 0.5;

    /// <summary>The share that makes two boxes one, when two of its runs saw them.</summary>
    public double SameAcrossRuns { get; init; } = 0.5;

    /// <summary>The share it takes within one run.</summary>
    public double SameInOneRun { get; init; } = 0.8;

    /// <summary>The share at which an animal in a person's place is that person.</summary>
    public double SameAsPerson { get; init; } = 0.8;

    /// <summary>The share of its first place something faint still covers when it counts as still.</summary>
    public double SameSpot { get; init; } = 0.8;

    /// <summary>How long a still spot is remembered once it isn't found any more.</summary>
    public TimeSpan ForgottenAfter { get; init; } = TimeSpan.FromMinutes(10);

    /// <summary>How many still spots are remembered.</summary>
    public int MostSpots { get; init; } = 50;

    /// <summary>Each setting and what it may be.</summary>
    private static IReadOnlyList<Rule> Rules =>
    [
        Rule.ForName(nameof(Folder)),
        Rule.For(nameof(StartTime), options => options.StartTime, SpotterRanges.StartTime),
        Rule.For(nameof(Threads), options => options.Threads, SpotterRanges.Threads),
        Rule.For(nameof(BoxScore), options => options.BoxScore, RfDetrRanges.BoxScore),
        Rule.For(nameof(FaintScore), options => options.FaintScore, RfDetrRanges.FaintScore),
        Rule.ForChoice<SpotterPieces>(nameof(Pieces)),
        Rule.For(nameof(CutEdge), options => options.CutEdge, RfDetrRanges.CutEdge),
        Rule.For(nameof(CutCovered), options => options.CutCovered, RfDetrRanges.CutCovered),
        Rule.For(nameof(SameAcrossRuns), options => options.SameAcrossRuns, RfDetrRanges.SameAcrossRuns),
        Rule.For(nameof(SameInOneRun), options => options.SameInOneRun, RfDetrRanges.SameInOneRun),
        Rule.For(nameof(SameAsPerson), options => options.SameAsPerson, RfDetrRanges.SameAsPerson),
        Rule.For(nameof(SameSpot), options => options.SameSpot, RfDetrRanges.SameSpot),
        Rule.For(nameof(ForgottenAfter), options => options.ForgottenAfter, RfDetrRanges.ForgottenAfter),
        Rule.For(nameof(MostSpots), options => options.MostSpots, RfDetrRanges.MostSpots)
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

        // Anything else would be looked for from wherever the program was started.
        if (!string.IsNullOrWhiteSpace(read.Folder) && !Path.IsPathFullyQualified(read.Folder))
        {
            var folder = new SettingKeyHoles(ConfigurationPath.Combine(section, nameof(Folder)));
            throw new DamagedSettingsException(SpotterUserText.FolderNotWhole, folder);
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

    /// <summary>What the model is made with.</summary>
    public RfDetrLimits ToLimits() => new(Threads, BoxScore, FaintScore, ToJoinLimits(), ToStillLimits());

    /// <summary>When two boxes are one.</summary>
    private JoinLimits ToJoinLimits() => new(CutEdge, CutCovered, SameAcrossRuns, SameInOneRun, SameAsPerson);

    /// <summary>When something faint counts as still.</summary>
    private StillLimits ToStillLimits() => new(SameSpot, ForgottenAfter, MostSpots);
}
