using System.Globalization;
using LouisAgent.Core.Config.Choices;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Messages.Holes.Sections;
using Nagwag.Bench.Cli.Starting.Sections.Agents;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Movements.Looking;
using Nagwag.Packs.Watch.Movements.Waking;

namespace Nagwag.Bench.Cli.Starting.Sections.Waking;

/// <summary>
/// How often the AI is woken for what the sensors notice, and what one of its turns may use. Whether it is woken at
/// all is a switch of its own.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record AwakeOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "Awake";

    /// <summary>
    /// The limits on money that a person's own file may still name. The model's provider holds what looking may cost,
    /// so here they set nothing.
    /// </summary>
    private static IReadOnlyList<string> HeldByTheProvider { get; } = ["DayDollars", "DayLooks", "TurnDollars"];

    /// <summary>
    /// Every name a person's own file may still hold that sets nothing. The watch waits for nobody in the chat.
    /// </summary>
    private static IReadOnlyList<string> SetNothing { get; } = [.. HeldByTheProvider, "WaitForPerson"];

    /// <summary>How long after a look the next may begin, while the sensors notice something.</summary>
    public TimeSpan NextLookAfter { get; init; } = WakeLimits.Default.NextLookAfter;

    /// <summary>The longest pause before a look by itself while photos show nobody; none for no pause.</summary>
    public TimeSpan LongestPause { get; init; } = WakeLimits.Default.LongestPause;

    /// <summary>How long until the person is told the same reason once more for why nobody could look.</summary>
    public TimeSpan NoLookToldAgainAfter { get; init; } = WakeLimits.Default.NoLookToldAgainAfter;

    /// <summary>The least time from a line of the watchman's to one that only says it is still looking.</summary>
    public TimeSpan StillLookingEvery { get; init; } = WakeLimits.Default.StillLookingEvery;

    /// <summary>The same to one that only says it still can't see, while look after look fails.</summary>
    public TimeSpan StillTryingEvery { get; init; } = WakeLimits.Default.StillTryingEvery;

    /// <summary>How long nothing is noticed before whoever comes next is a new visit.</summary>
    public TimeSpan VisitOverAfter { get; init; } = WakeLimits.Default.VisitOverAfter;

    /// <summary>The longest one turn may take.</summary>
    public TimeSpan TurnTime { get; init; } = WakeLimits.Default.TurnTime;

    /// <summary>How long the AI's words may take before the program tells by itself what has to be told.</summary>
    public TimeSpan WordsWithin { get; init; } = WakeLimits.Default.WordsWithin;

    /// <summary>How long its looks may be at a smaller size before one is at full size.</summary>
    public TimeSpan FullLookEvery { get; init; } = WakeLimits.Default.FullLookEvery;

    /// <summary>How long after a step the same one of the same person wakes the AI again.</summary>
    public TimeSpan SameStepAgainAfter { get; init; } = WakeLimits.Default.SameStepAgainAfter;

    /// <summary>How long after a question about one person's hands the next may be asked; none for no such.</summary>
    public TimeSpan HandsEvery { get; init; } = WakeLimits.Default.HandsEvery;

    /// <summary>How often the Eye takes a photo while the sensors notice something; none for one at a time.</summary>
    public TimeSpan PhotoEvery { get; init; } = WakeLimits.Default.PhotoEvery;

    /// <summary>Whether the watch may ask what somebody is doing across previously taken photos.</summary>
    public bool ReadVisitActions { get; init; } = WakeLimits.Default.ReadVisitActions;

    /// <summary>
    /// Whether the Eye takes a photo every half second while somebody moves, which the AI looks at three seconds at a
    /// time. <see cref="PhotoEvery"/> does nothing then.
    /// </summary>
    public bool FastPhotos { get; init; } = WakeLimits.Default.FastPhotos;

    /// <summary>
    /// How hard a model thinks for its looks and for the AI's turn, whatever its profile says. An agent's own effort
    /// goes before it.
    /// </summary>
    public ThinkingEffort Thinking { get; init; } = ThinkingEffort.Off;

    /// <summary>
    /// How hard the Manager agent thinks when it is woken, over every other setting; none leaves it to those. The
    /// Looking agent and the chat never go by it.
    /// </summary>
    public ThinkingEffort? ManagerThinking { get; init; }

    /// <summary>The most tools one turn may call.</summary>
    public int ToolCalls { get; init; } = WakeLimits.Default.ToolCalls;

    /// <summary>
    /// How many looks one turn has at its one photo; none when the person wrote none, and it has the most that fit.
    /// </summary>
    public int? Looks { get; init; }

    /// <summary>The most letters of its answer that are shown.</summary>
    public int AnswerLetters { get; init; } = WakeLimits.Default.AnswerLetters;

    /// <summary>How many offered photos stay in memory while the chat runs.</summary>
    public int PhotosKept { get; init; } = WakeLimits.Default.PhotosKept;

    /// <summary>How large those may be together.</summary>
    public int PhotoBytes { get; init; } = WakeLimits.Default.PhotoBytes;

    /// <summary>Each setting and its range.</summary>
    private static IReadOnlyList<SettingRule<AwakeOptions>> Rules =>
    [
        SettingRule<AwakeOptions>.For(nameof(NextLookAfter), options => options.NextLookAfter,
            WakeLimits.NextLookAfterRange),
        SettingRule<AwakeOptions>.For(nameof(LongestPause), options => options.LongestPause,
            WakeLimits.LongestPauseRange),
        SettingRule<AwakeOptions>.For(nameof(NoLookToldAgainAfter), options => options.NoLookToldAgainAfter,
            WakeLimits.NoLookToldAgainAfterRange),
        SettingRule<AwakeOptions>.For(nameof(StillLookingEvery), options => options.StillLookingEvery,
            WakeLimits.StillLookingEveryRange),
        SettingRule<AwakeOptions>.For(nameof(StillTryingEvery), options => options.StillTryingEvery,
            WakeLimits.StillTryingEveryRange),
        SettingRule<AwakeOptions>.For(nameof(VisitOverAfter), options => options.VisitOverAfter,
            WakeLimits.VisitOverAfterRange),
        SettingRule<AwakeOptions>.For(nameof(TurnTime), options => options.TurnTime, WakeLimits.TurnTimeRange),
        SettingRule<AwakeOptions>.For(nameof(WordsWithin), options => options.WordsWithin,
            WakeLimits.WordsWithinRange),
        SettingRule<AwakeOptions>.For(nameof(FullLookEvery), options => options.FullLookEvery,
            WakeLimits.FullLookEveryRange),
        SettingRule<AwakeOptions>.For(nameof(SameStepAgainAfter), options => options.SameStepAgainAfter,
            WakeLimits.SameStepAgainAfterRange),
        SettingRule<AwakeOptions>.For(nameof(HandsEvery), options => options.HandsEvery, WakeLimits.HandsEveryRange),
        SettingRule<AwakeOptions>.For(nameof(PhotoEvery), options => options.PhotoEvery, WakeLimits.PhotoEveryRange),
        SettingRule<AwakeOptions>.ForSwitch(nameof(ReadVisitActions)),
        SettingRule<AwakeOptions>.ForSwitch(nameof(FastPhotos)),
        SettingRule<AwakeOptions>.ForChoice<ThinkingEffort>(nameof(Thinking)),
        SettingRule<AwakeOptions>.ForOptionalChoice<ThinkingEffort>(nameof(ManagerThinking)),
        SettingRule<AwakeOptions>.For(nameof(ToolCalls), options => options.ToolCalls, WakeLimits.ToolCallsRange),
        SettingRule<AwakeOptions>.ForOptional(nameof(Looks), options => options.Looks, WakeLimits.LooksInATurnRange),
        SettingRule<AwakeOptions>.For(nameof(AnswerLetters), options => options.AnswerLetters,
            WakeLimits.AnswerLettersRange),
        SettingRule<AwakeOptions>.For(nameof(PhotosKept), options => options.PhotosKept, WakeLimits.PhotosKeptRange),
        SettingRule<AwakeOptions>.For(nameof(PhotoBytes), options => options.PhotoBytes, WakeLimits.PhotoBytesRange)
    ];

    /// <summary>Which of the old limits on money are still written, by their whole names, whatever they hold.</summary>
    public static IReadOnlyList<string> FindOldLimits(IConfiguration settings) =>
        SettingsSection.FindWritten(settings, Section, HeldByTheProvider);

    /// <summary>The settings, at their defaults where nobody set one.</summary>
    /// <param name="settings">The program's settings.</param>
    /// <param name="onePicture">How long the reader may take over a turn's picture, by those same settings.</param>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static AwakeOptions ReadFrom(IConfiguration settings, TimeSpan onePicture)
    {
        var options = SettingsSection.Read(settings, Section, Rules, SetNothing);
        RequireRoom(nameof(VisitOverAfter), options.VisitOverAfter, WakeLimits.LeastVisitFor(options.NextLookAfter),
            $"{Section}:{nameof(NextLookAfter)}");
        // In a turn shorter than this a slow reading would never come to its end, and nothing would be told of it.
        RequireRoom(nameof(TurnTime), options.TurnTime, WakeLimits.LeastTimeFor(looks: 1, onePicture),
            $"{PictureReadingOptions.Section}:{nameof(PictureReadingOptions.OnePicture)}");
        // Only looks the person wrote can be too many. Without them the turn has as many as fit.
        if (options.Looks is not { } looks) return options;

        const string besides = $"{Section}:{nameof(Looks)}";
        RequireRoom(nameof(ToolCalls), options.ToolCalls, WakeLimits.LeastCallsFor(looks), besides);
        RequireRoom(nameof(TurnTime), options.TurnTime, WakeLimits.LeastTimeFor(looks, onePicture), besides);
        return options;
    }

    /// <summary>Refuses a setting that is too small for what another one, by its whole name, asks.</summary>
    private static void RequireRoom<T>(string name, T held, T least, string other)
        where T : IComparable<T>
    {
        if (held.CompareTo(least) >= 0) return;

        var room = new SettingRoomHoles($"{Section}:{name}", other,
            string.Create(CultureInfo.InvariantCulture, $"{least}"));
        throw new DamagedSettingsException(room);
    }

    /// <summary>The limits the waking keeps to.</summary>
    /// <param name="photo">Those for a photo that nobody asked for.</param>
    /// <param name="givesPlaces">Whether the model says where in the photo it sees things, which takes a while.</param>
    /// <param name="onePicture">How long the reader may take over a turn's picture.</param>
    public WakeLimits ToLimits(EventPhotoLimits photo, bool givesPlaces, TimeSpan onePicture) => WakeLimits.Default with
    {
        NextLookAfter = NextLookAfter,
        LongestPause = LongestPause,
        NoLookToldAgainAfter = NoLookToldAgainAfter,
        StillLookingEvery = StillLookingEvery,
        StillTryingEvery = StillTryingEvery,
        FullLookEvery = FullLookEvery,
        SameStepAgainAfter = SameStepAgainAfter,
        HandsEvery = HandsEvery,
        // The two would ask one camera at two paces.
        PhotoEvery = FastPhotos ? TimeSpan.Zero : PhotoEvery,
        ReadVisitActions = ReadVisitActions,
        FastPhotos = FastPhotos,
        VisitOverAfter = VisitOverAfter,
        TurnTime = TurnTime,
        WordsWithin = WordsWithin,
        Thinking = AgentChoice.ReasoningOf(Thinking),
        ToolCalls = ToolCalls,
        LooksInATurn = Looks ?? WakeLimits.MostLooksFor(ToolCalls, TurnTime, givesPlaces, onePicture),
        AnswerLetters = AnswerLetters,
        PhotosKept = PhotosKept,
        PhotoBytes = PhotoBytes,
        Photo = photo
    };
}
