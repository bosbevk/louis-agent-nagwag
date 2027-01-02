using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes.Sections;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Stills.Fixed;
using Nagwag.Spotter.RfDetr;

namespace Nagwag.Bench.Cli.Starting.Sections.Finding;

/// <summary>
/// Where the program that finds people on a photo has its files, how hard it works, and how long a look waits for it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record SpotterOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "Spotter";

    /// <summary>The folder's name beside the program's own folder, where nobody set another.</summary>
    private const string OwnFolder = "spotter";

    /// <summary>The folder with its files, a full path; blank means the one beside the program's folder.</summary>
    public string Folder { get; init; } = "";

    /// <summary>How many of the computer's threads it works on.</summary>
    public int Threads { get; init; } = 4;

    /// <summary>Which of the computer's graphics cards it looks on, from 0.</summary>
    public int Card { get; init; }

    /// <summary>How sure it has to be of somebody to say so.</summary>
    public double BoxScore { get; init; } = 0.3;

    /// <summary>The longest one photo may take it.</summary>
    public TimeSpan LongestLook { get; init; } = TimeSpan.FromSeconds(1.5);

    /// <summary>How long a look waits for it before it goes on without.</summary>
    public TimeSpan LookWaits { get; init; } = SpotLimits.Default.LookWaits;

    /// <summary>The most close-ups a model gets with one question.</summary>
    public int CloseUps { get; init; } = SpotLimits.Default.CloseUps;

    /// <summary>How long an animal has to be found at one place to be part of the view.</summary>
    public TimeSpan AnimalStaysFor { get; init; } = FixedAnimalLimits.Default.StaysFor;

    /// <summary>On how many photos it has to be found there.</summary>
    public int AnimalPhotos { get; init; } = FixedAnimalLimits.Default.Photos;

    /// <summary>The share two boxes have in common when they are at one place.</summary>
    public double AnimalOverlap { get; init; } = FixedAnimalLimits.Default.Overlap;

    /// <summary>How long after an animal was last found at a place the place is forgotten.</summary>
    public TimeSpan AnimalForgottenAfter { get; init; } = FixedAnimalLimits.Default.ForgottenAfter;

    /// <summary>Each setting and its range.</summary>
    private static IReadOnlyList<SettingRule<SpotterOptions>> Rules =>
    [
        SettingRule<SpotterOptions>.ForName(nameof(Folder)),
        SettingRule<SpotterOptions>.For(nameof(Threads), options => options.Threads, SpotterRanges.Threads),
        SettingRule<SpotterOptions>.For(nameof(Card), options => options.Card, SpotterRanges.Card),
        SettingRule<SpotterOptions>.For(nameof(BoxScore), options => options.BoxScore, SpotterRanges.BoxScore),
        SettingRule<SpotterOptions>.For(nameof(LongestLook), options => options.LongestLook,
            SpotterRanges.LongestLook),
        SettingRule<SpotterOptions>.For(nameof(LookWaits), options => options.LookWaits, SpotLimits.LookWaitsRange),
        SettingRule<SpotterOptions>.For(nameof(CloseUps), options => options.CloseUps, SpotLimits.CloseUpsRange),
        SettingRule<SpotterOptions>.For(nameof(AnimalStaysFor), options => options.AnimalStaysFor,
            FixedAnimalLimits.StaysForRange),
        SettingRule<SpotterOptions>.For(nameof(AnimalPhotos), options => options.AnimalPhotos,
            FixedAnimalLimits.PhotosRange),
        SettingRule<SpotterOptions>.For(nameof(AnimalOverlap), options => options.AnimalOverlap,
            FixedAnimalLimits.OverlapRange),
        SettingRule<SpotterOptions>.For(nameof(AnimalForgottenAfter), options => options.AnimalForgottenAfter,
            FixedAnimalLimits.ForgottenAfterRange)
    ];

    /// <summary>The settings, at their defaults where nobody set one.</summary>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static SpotterOptions ReadFrom(IConfiguration settings)
    {
        var options = SettingsSection.Read(settings, Section, Rules);
        if (string.IsNullOrWhiteSpace(options.Folder) || Path.IsPathFullyQualified(options.Folder)) return options;

        var folder = new SettingKeyHoles($"{Section}:{nameof(Folder)}");
        throw new DamagedSettingsException(SettingUserText.SettingNotAFullPath, folder);
    }

    /// <summary>The folder in full, for a program that runs from this one.</summary>
    public string FindFolder(string programsFolder) => string.IsNullOrWhiteSpace(Folder)
        ? Path.GetFullPath(Path.Combine(programsFolder, "..", OwnFolder))
        : Folder;

    /// <summary>What the finder itself keeps to.</summary>
    public RfDetrLimits ToFinderLimits() => new(Threads, BoxScore);

    /// <summary>What the watch keeps to with it.</summary>
    public SpotLimits ToWatchLimits() => SpotLimits.Default with
    {
        LookWaits = LookWaits,
        CloseUps = CloseUps,
        FixedAnimals = FixedAnimalLimits.Default with
        {
            StaysFor = AnimalStaysFor,
            Photos = AnimalPhotos,
            Overlap = AnimalOverlap,
            ForgottenAfter = AnimalForgottenAfter
        }
    };
}
