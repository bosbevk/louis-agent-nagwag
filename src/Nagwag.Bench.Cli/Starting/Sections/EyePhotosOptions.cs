using Microsoft.Extensions.Configuration;
using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Bench.Cli.Starting.Sections;

/// <summary>
/// How long a photo may wait and take, how big the reply may be and how much of the Eye's words to keep.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record EyePhotosOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "EyePhotos";

    /// <summary>The time for one try, from the first word to the Eye to the whole picture.</summary>
    public TimeSpan Time { get; init; } = PhotoLimits.Default.Time;

    /// <summary>The longest wait before each try while the camera is at work for somebody else.</summary>
    public TimeSpan TurnWait { get; init; } = PhotoLimits.Default.TurnWait;

    /// <summary>The most bytes one reply of the Eye's may hold.</summary>
    public int ReplyBytes { get; init; } = PhotoLimits.Default.ReplyBytes;

    /// <summary>The most letters of the Eye's own words to keep.</summary>
    public int SaidLetters { get; init; } = PhotoLimits.Default.SaidLetters;

    /// <summary>Each setting and its range.</summary>
    private static IReadOnlyList<SettingRule<EyePhotosOptions>> Rules =>
    [
        SettingRule<EyePhotosOptions>.For(nameof(Time), options => options.Time, PhotoLimits.TimeRange),
        SettingRule<EyePhotosOptions>.For(nameof(TurnWait), options => options.TurnWait, PhotoLimits.TurnWaitRange),
        SettingRule<EyePhotosOptions>.For(nameof(ReplyBytes), options => options.ReplyBytes,
            PhotoLimits.ReplyBytesRange),
        SettingRule<EyePhotosOptions>.For(nameof(SaidLetters), options => options.SaidLetters,
            PhotoLimits.SaidLettersRange)
    ];

    /// <summary>The settings, at their defaults where nobody set one.</summary>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static EyePhotosOptions ReadFrom(IConfiguration settings) =>
        SettingsSection.Read(settings, Section, Rules);

    /// <summary>The limits the pack's photographer keeps to; the one nobody can set stays as it is.</summary>
    public PhotoLimits ToLimits() => PhotoLimits.Default with
    {
        ReplyBytes = ReplyBytes,
        Time = Time,
        SaidLetters = SaidLetters,
        TurnWait = TurnWait
    };
}
