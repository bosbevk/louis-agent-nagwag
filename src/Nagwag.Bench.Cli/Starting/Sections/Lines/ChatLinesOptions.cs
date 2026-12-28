using Microsoft.Extensions.Configuration;
using Nagwag.Packs.Watch.Telling;

namespace Nagwag.Bench.Cli.Starting.Sections.Lines;

/// <summary>How often the chat speaks first about what the Eye notices, and how long it gathers the rest.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record ChatLinesOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "ChatLines";

    /// <summary>The most lines each sensor may have in hand.</summary>
    public int InHand { get; init; } = LineLimits.Default.Stock;

    /// <summary>How long before the same sensor may have another line.</summary>
    public TimeSpan LineGap { get; init; } = LineLimits.Default.LineGap;

    /// <summary>How long the oldest thing that was only counted waits for the message that tells it.</summary>
    public TimeSpan GatherAfter { get; init; } = LineLimits.Default.GatherAfter;

    /// <summary>How long makes a run of the same, and how often the chat then tells it.</summary>
    public TimeSpan SameAgainAfter { get; init; } = LineLimits.Default.Hour;

    /// <summary>Each setting and its range.</summary>
    private static IReadOnlyList<SettingRule<ChatLinesOptions>> Rules =>
    [
        SettingRule<ChatLinesOptions>.For(nameof(InHand), options => options.InHand, LineLimits.StockRange),
        SettingRule<ChatLinesOptions>.For(nameof(LineGap), options => options.LineGap, LineLimits.LineGapRange),
        SettingRule<ChatLinesOptions>.For(nameof(GatherAfter), options => options.GatherAfter,
            LineLimits.GatherAfterRange),
        SettingRule<ChatLinesOptions>.For(nameof(SameAgainAfter), options => options.SameAgainAfter,
            LineLimits.HourRange)
    ];

    /// <summary>The settings, at their defaults where nobody set one.</summary>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static ChatLinesOptions ReadFrom(IConfiguration settings) =>
        SettingsSection.Read(settings, Section, Rules);

    /// <summary>The limits the chat's lines keep to; those nobody can set stay as they are.</summary>
    public LineLimits ToLimits() => LineLimits.Default with
    {
        Stock = InHand,
        LineGap = LineGap,
        GatherAfter = GatherAfter,
        Hour = SameAgainAfter
    };
}
