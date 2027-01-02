using Microsoft.Extensions.Configuration;
using Nagwag.Packs.Watch.Movements.Story.Room.AtOnce;

namespace Nagwag.Bench.Cli.Starting.Sections.AtOnce;

/// <summary>What the program warns the person of at once, whatever the AI makes of it.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record WarnAtOnceOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "WarnAtOnce";

    /// <summary>Of what looks like a weapon or a tool to break in with.</summary>
    public bool Weapon { get; init; } = AtOnceList.Default.Weapon;

    /// <summary>Of somebody who tries a gate, a door or a car.</summary>
    public bool GettingIn { get; init; } = AtOnceList.Default.GettingIn;

    /// <summary>Of somebody who climbs a wall or a fence.</summary>
    public bool Climbing { get; init; } = AtOnceList.Default.Climbing;

    /// <summary>Of a covered face at night.</summary>
    public bool CoveredFaceAtNight { get; init; } = AtOnceList.Default.CoveredFaceAtNight;

    /// <summary>Of somebody who stays long.</summary>
    public bool StayingLong { get; init; } = AtOnceList.Default.StayingLong;

    /// <summary>How long somebody may be there before that is long.</summary>
    public TimeSpan StaysLongAfter { get; init; } = AtOnceList.Default.StaysLongAfter;

    /// <summary>The time of day at which the night begins.</summary>
    public TimeSpan NightFrom { get; init; } = AtOnceList.Default.NightFrom;

    /// <summary>The time of day at which it ends.</summary>
    public TimeSpan NightUntil { get; init; } = AtOnceList.Default.NightUntil;

    /// <summary>Each setting and its range.</summary>
    private static IReadOnlyList<SettingRule<WarnAtOnceOptions>> Rules =>
    [
        SettingRule<WarnAtOnceOptions>.ForSwitch(nameof(Weapon)),
        SettingRule<WarnAtOnceOptions>.ForSwitch(nameof(GettingIn)),
        SettingRule<WarnAtOnceOptions>.ForSwitch(nameof(Climbing)),
        SettingRule<WarnAtOnceOptions>.ForSwitch(nameof(CoveredFaceAtNight)),
        SettingRule<WarnAtOnceOptions>.ForSwitch(nameof(StayingLong)),
        SettingRule<WarnAtOnceOptions>.For(nameof(StaysLongAfter), options => options.StaysLongAfter,
            AtOnceList.StaysLongAfterRange),
        SettingRule<WarnAtOnceOptions>.For(nameof(NightFrom), options => options.NightFrom, AtOnceList.NightFromRange),
        SettingRule<WarnAtOnceOptions>.For(nameof(NightUntil), options => options.NightUntil,
            AtOnceList.NightUntilRange)
    ];

    /// <summary>The settings, at their defaults where nobody set one.</summary>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static WarnAtOnceOptions ReadFrom(IConfiguration settings) =>
        SettingsSection.Read(settings, Section, Rules);

    /// <summary>The list as the watch goes by it.</summary>
    public AtOnceList ToList() => AtOnceList.Default with
    {
        Weapon = Weapon,
        GettingIn = GettingIn,
        Climbing = Climbing,
        CoveredFaceAtNight = CoveredFaceAtNight,
        StayingLong = StayingLong,
        StaysLongAfter = StaysLongAfter,
        NightFrom = NightFrom,
        NightUntil = NightUntil
    };
}
