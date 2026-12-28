using System.Buffers;
using System.Globalization;
using System.Text;

namespace Nagwag.Devices.Service.Diagnostics;

/// <summary>
/// A word of why for the device's own log, a failure's type and message or the end of a driver's own words, on one
/// clean line of at most 200 letters, so it can never write a line of its own into the log or turn a line around.
/// </summary>
/// <remarks>
/// It goes no further than the log. A clean message can still name a path or a host, so what leaves the device is a
/// code of its own, never this text. Only what a caller sent goes back, to that same caller.
/// </remarks>
/// <seealso href="https://cheatsheetseries.owasp.org/cheatsheets/Logging_Cheat_Sheet.html">OWASP's Logging Cheat Sheet: sanitise CR, LF and delimiters, and limit the size</seealso>
public static class DiagnosticText
{
    /// <summary>The most the word of why keeps, so a long message never fills the log.</summary>
    public const int MaxLength = 200;

    /// <summary>The most a name somebody else gave keeps, which leaves room for what is said of it.</summary>
    private const int MaxNameLength = 64;

    /// <summary>The most of what a caller sent that a refusal says back to him.</summary>
    private const int MaxSentLength = 100;

    /// <summary>
    /// The marks, embeddings, overrides and isolates that turn the direction text is shown in. A zero-width joiner is
    /// not one of them: it holds an emoji's parts together.
    /// </summary>
    private static readonly SearchValues<char> DirectionControls = SearchValues.Create(
        "\U0000061C\U0000200E\U0000200F\U0000202A\U0000202B\U0000202C\U0000202D\U0000202E" +
        "\U00002066\U00002067\U00002068\U00002069");

    /// <summary>The failure's type and message on one clean line, cut on the edge of a whole character.</summary>
    public static string From(Exception failure)
    {
        var type = failure.GetType().Name;
        var message = OnOneLine(failure.Message);
        var text = message.Length == 0 ? type : $"{type}: {message}";
        return CutAtAWholeCharacter(text, MaxLength);
    }

    /// <summary>A name somebody else gave, on one clean line, cut short so it never fills the log.</summary>
    public static string NameOnOneLine(string name) => CutAtAWholeCharacter(OnOneLine(name), MaxNameLength);

    /// <summary>What a caller sent, on one clean line, cut short, for the refusal that says it back to him.</summary>
    public static string WhatWasSent(string sent) => CutAtAWholeCharacter(OnOneLine(sent), MaxSentLength);

    /// <summary>
    /// The end of what a driver said, on one clean line, since a program says why it failed last; none at all when it
    /// said nothing.
    /// </summary>
    public static string FromEnd(string? detail) => EndAtAWholeCharacter(OnOneLine(detail ?? string.Empty));

    /// <summary>
    /// The words of the text with one space between each: every run of white space, control characters, line
    /// separators and direction controls is one gap, and none is kept at either end.
    /// </summary>
    private static string OnOneLine(string text)
    {
        var line = new StringBuilder(text.Length);
        var gap = false;
        foreach (var letter in text)
        {
            // A gap is written only once the next word comes, so none is left at the end, and none at the start.
            if (IsGap(letter))
            {
                gap = line.Length > 0;
                continue;
            }

            if (gap)
                line.Append(' ');
            gap = false;
            line.Append(letter);
        }

        return line.ToString();
    }

    /// <summary>Whether a letter only separates words, or could break the line or turn its direction.</summary>
    private static bool IsGap(char letter) =>
        char.IsWhiteSpace(letter) || char.IsControl(letter) || DirectionControls.Contains(letter);

    /// <summary>
    /// The longest start of the text, within the bound, that ends on the edge of a whole character as a reader sees it,
    /// so an emoji of several code points is kept whole or left out whole.
    /// </summary>
    private static string CutAtAWholeCharacter(string text, int most)
    {
        if (text.Length <= most)
            return text;

        var kept = 0;
        while (kept + StringInfo.GetNextTextElementLength(text, kept) <= most)
            kept += StringInfo.GetNextTextElementLength(text, kept);

        return text[..kept].TrimEnd();
    }

    /// <summary>The longest end of the text, within the bound, that starts on the edge of a whole character.</summary>
    private static string EndAtAWholeCharacter(string text)
    {
        // Counted from the front, since only from there is it known where one character ends and the next begins.
        var left = 0;
        while (text.Length - left > MaxLength)
            left += StringInfo.GetNextTextElementLength(text, left);

        return text[left..].TrimStart();
    }
}
