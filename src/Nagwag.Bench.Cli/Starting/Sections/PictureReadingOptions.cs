using Microsoft.Extensions.Configuration;
using Nagwag.Packs.Watch.Reading;

namespace Nagwag.Bench.Cli.Starting.Sections;

/// <summary>
/// The limits of having a picture read, from the chat's settings: how long the AI may take, how big what is sent may
/// be, how long its answer may be, and the room it is told of and held to.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record PictureReadingOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "PictureReading";

    /// <summary>The time for one picture.</summary>
    public TimeSpan OnePicture { get; init; } = ReadingLimits.Default.OnePicture;

    /// <summary>The time for several pictures.</summary>
    public TimeSpan SeveralPictures { get; init; } = ReadingLimits.Default.SeveralPictures;

    /// <summary>The biggest picture that is sent.</summary>
    public int PictureBytes { get; init; } = ReadingLimits.Default.PictureBytes;

    /// <summary>The most all the pictures of one request may take together.</summary>
    public int TogetherBytes { get; init; } = ReadingLimits.Default.TogetherBytes;

    /// <summary>The longest answer, in tokens.</summary>
    public int AnswerTokens { get; init; } = ReadingLimits.Default.AnswerTokens;

    /// <summary>The lines the AI is told each list has room for.</summary>
    public int ToldLines { get; init; } = ReadingLimits.Default.Told.Lines;

    /// <summary>The letters the AI is told each line has room for.</summary>
    public int ToldLetters { get; init; } = ReadingLimits.Default.Told.Letters;

    /// <summary>The lines of a list that are read; what comes after them is left out.</summary>
    public int HeldLines { get; init; } = ReadingLimits.Default.Held.Lines;

    /// <summary>The letters of a line that are read; what comes after them is cut off.</summary>
    public int HeldLetters { get; init; } = ReadingLimits.Default.Held.Letters;

    /// <summary>The longest side of the small copy read at first sight, in pixels.</summary>
    public int FirstSide { get; init; } = ReadingLimits.Default.FirstSide;

    /// <summary>Each setting and its range.</summary>
    private static IReadOnlyList<SettingRule<PictureReadingOptions>> Rules =>
    [
        SettingRule<PictureReadingOptions>.For(nameof(OnePicture), options => options.OnePicture,
            ReadingLimits.OnePictureRange),
        SettingRule<PictureReadingOptions>.For(nameof(SeveralPictures), options => options.SeveralPictures,
            ReadingLimits.SeveralPicturesRange),
        SettingRule<PictureReadingOptions>.For(nameof(PictureBytes), options => options.PictureBytes,
            ReadingLimits.PictureBytesRange),
        SettingRule<PictureReadingOptions>.For(nameof(TogetherBytes), options => options.TogetherBytes,
            ReadingLimits.TogetherBytesRange),
        SettingRule<PictureReadingOptions>.For(nameof(AnswerTokens), options => options.AnswerTokens,
            ReadingLimits.AnswerTokensRange),
        SettingRule<PictureReadingOptions>.For(nameof(ToldLines), options => options.ToldLines,
            ReadingLimits.ToldLinesRange),
        SettingRule<PictureReadingOptions>.For(nameof(ToldLetters), options => options.ToldLetters,
            ReadingLimits.ToldLettersRange),
        SettingRule<PictureReadingOptions>.For(nameof(HeldLines), options => options.HeldLines,
            ReadingLimits.HeldLinesRange),
        SettingRule<PictureReadingOptions>.For(nameof(HeldLetters), options => options.HeldLetters,
            ReadingLimits.HeldLettersRange),
        SettingRule<PictureReadingOptions>.For(nameof(FirstSide), options => options.FirstSide,
            ReadingLimits.FirstSideRange)
    ];

    /// <summary>The settings, at their defaults where nobody set one.</summary>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static PictureReadingOptions ReadFrom(IConfiguration settings) =>
        SettingsSection.Read(settings, Section, Rules);

    /// <summary>The limits the pack's reader keeps to.</summary>
    public ReadingLimits ToLimits() => ReadingLimits.Default with
    {
        OnePicture = OnePicture,
        SeveralPictures = SeveralPictures,
        PictureBytes = PictureBytes,
        TogetherBytes = TogetherBytes,
        AnswerTokens = AnswerTokens,
        FirstSide = FirstSide,
        Told = new FormRoom(ToldLines, ToldLetters),
        Held = new FormRoom(HeldLines, HeldLetters)
    };
}
