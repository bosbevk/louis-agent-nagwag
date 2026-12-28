using System.Globalization;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Messages.Holes.Sections;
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

    /// <summary>How many times an hour it may be woken.</summary>
    public int TurnsAnHour { get; init; } = LookLimits.Default.MostAnHour;

    /// <summary>How many of those only a new visit may use.</summary>
    public int KeptForNewVisits { get; init; } = LookLimits.Default.KeptForNewVisits;

    /// <summary>How long after a visit's first turn the second may come.</summary>
    public TimeSpan LookAgainAfter { get; init; } = WakeLimits.Default.LookAgainAfter;

    /// <summary>How long after each later turn the next may come.</summary>
    public TimeSpan ThenEvery { get; init; } = WakeLimits.Default.ThenEvery;

    /// <summary>How long nothing is noticed before whoever comes next is a new visit.</summary>
    public TimeSpan VisitOverAfter { get; init; } = WakeLimits.Default.VisitOverAfter;

    /// <summary>The longest a turn waits for a person who is busy in the chat.</summary>
    public TimeSpan WaitForPerson { get; init; } = WakeLimits.Default.WaitForPerson;

    /// <summary>The longest one turn may take.</summary>
    public TimeSpan TurnTime { get; init; } = WakeLimits.Default.TurnTime;

    /// <summary>The most tools one turn may call.</summary>
    public int ToolCalls { get; init; } = WakeLimits.Default.ToolCalls;

    /// <summary>
    /// How many looks one turn has at its one photo; none when the person wrote none, and it has the most that fit.
    /// </summary>
    public int? Looks { get; init; }

    /// <summary>What one turn may cost, in US dollars.</summary>
    public decimal TurnDollars { get; init; } = WakeLimits.Default.TurnDollars;

    /// <summary>The most letters of its answer that are shown.</summary>
    public int AnswerLetters { get; init; } = WakeLimits.Default.AnswerLetters;

    /// <summary>How many offered photos stay in memory while the chat runs.</summary>
    public int PhotosKept { get; init; } = WakeLimits.Default.PhotosKept;

    /// <summary>How large those may be together.</summary>
    public int PhotoBytes { get; init; } = WakeLimits.Default.PhotoBytes;

    /// <summary>Each setting and its range.</summary>
    private static IReadOnlyList<SettingRule<AwakeOptions>> Rules =>
    [
        SettingRule<AwakeOptions>.For(nameof(TurnsAnHour), options => options.TurnsAnHour,
            LookLimits.MostAnHourRange),
        SettingRule<AwakeOptions>.For(nameof(KeptForNewVisits), options => options.KeptForNewVisits,
            LookLimits.KeptForNewVisitsRange),
        SettingRule<AwakeOptions>.For(nameof(LookAgainAfter), options => options.LookAgainAfter,
            WakeLimits.LookAgainAfterRange),
        SettingRule<AwakeOptions>.For(nameof(ThenEvery), options => options.ThenEvery, WakeLimits.ThenEveryRange),
        SettingRule<AwakeOptions>.For(nameof(VisitOverAfter), options => options.VisitOverAfter,
            WakeLimits.VisitOverAfterRange),
        SettingRule<AwakeOptions>.For(nameof(WaitForPerson), options => options.WaitForPerson,
            WakeLimits.WaitForPersonRange),
        SettingRule<AwakeOptions>.For(nameof(TurnTime), options => options.TurnTime, WakeLimits.TurnTimeRange),
        SettingRule<AwakeOptions>.For(nameof(ToolCalls), options => options.ToolCalls, WakeLimits.ToolCallsRange),
        SettingRule<AwakeOptions>.ForOptional(nameof(Looks), options => options.Looks, WakeLimits.LooksInATurnRange),
        SettingRule<AwakeOptions>.For(nameof(TurnDollars), options => options.TurnDollars,
            WakeLimits.TurnDollarsRange),
        SettingRule<AwakeOptions>.For(nameof(AnswerLetters), options => options.AnswerLetters,
            WakeLimits.AnswerLettersRange),
        SettingRule<AwakeOptions>.For(nameof(PhotosKept), options => options.PhotosKept, WakeLimits.PhotosKeptRange),
        SettingRule<AwakeOptions>.For(nameof(PhotoBytes), options => options.PhotoBytes, WakeLimits.PhotoBytesRange)
    ];

    /// <summary>The settings, at their defaults where nobody set one.</summary>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static AwakeOptions ReadFrom(IConfiguration settings)
    {
        var options = SettingsSection.Read(settings, Section, Rules);
        // Only looks the person wrote can be too many. Without them another number of theirs never stops the start.
        if (options.Looks is not { } looks) return options;

        RequireRoom(nameof(ToolCalls), options.ToolCalls, WakeLimits.LeastCallsFor(looks));
        RequireRoom(nameof(TurnTime), options.TurnTime, WakeLimits.LeastTimeFor(looks));
        RequireRoom(nameof(TurnDollars), options.TurnDollars, WakeLimits.LeastDollarsFor(looks));
        return options;
    }

    /// <summary>Refuses a setting that is too small for the looks of one turn.</summary>
    private static void RequireRoom<T>(string name, T held, T least)
        where T : IComparable<T>
    {
        if (held.CompareTo(least) >= 0) return;

        var room = new SettingRoomHoles($"{Section}:{name}", $"{Section}:{nameof(Looks)}",
            string.Create(CultureInfo.InvariantCulture, $"{least}"));
        throw new DamagedSettingsException(room);
    }

    /// <summary>The limits the waking keeps to.</summary>
    /// <param name="photo">Those for a photo that nobody asked for.</param>
    /// <param name="givesPlaces">Whether the model says where in the photo it sees things, which takes a while.</param>
    public WakeLimits ToLimits(EventPhotoLimits photo, bool givesPlaces) => WakeLimits.Default with
    {
        Looks = LookLimits.Default with { MostAnHour = TurnsAnHour, KeptForNewVisits = KeptForNewVisits },
        LookAgainAfter = LookAgainAfter,
        ThenEvery = ThenEvery,
        VisitOverAfter = VisitOverAfter,
        WaitForPerson = WaitForPerson,
        TurnTime = TurnTime,
        ToolCalls = ToolCalls,
        LooksInATurn = Looks ?? WakeLimits.MostLooksFor(ToolCalls, TurnTime, TurnDollars, givesPlaces),
        TurnDollars = TurnDollars,
        AnswerLetters = AnswerLetters,
        PhotosKept = PhotosKept,
        PhotoBytes = PhotoBytes,
        Photo = photo
    };
}
