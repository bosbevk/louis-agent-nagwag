using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Xml;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Speaking;
using Nagwag.Packs.Watch.Messages.Speaking.Holes;

namespace Nagwag.Packs.Watch.Speaking;

/// <summary>
/// Which words may be said aloud: how many characters at once, and only plain ones on one line. It says whether they
/// may be said, and if not, why.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
public sealed record WordsLimits(int MostLetters)
{
    /// <summary>The limits a program runs with.</summary>
    public static WordsLimits Default { get; } = new(MostLetters: 160);

    /// <summary>
    /// The longest text there may be as the computer stores it, where a smile takes two places and so does a letter
    /// with a loose accent.
    /// </summary>
    private int MostStored => 2 * MostLetters;

    /// <summary>
    /// Takes words that every voice can be given as they are written. Otherwise it says why not, in words for the
    /// model that asked.
    /// </summary>
    public bool TryAccept(string? words, [MaybeNullWhen(true)] out string refusal)
    {
        refusal = FindWhyNot(words);
        return refusal is null;
    }

    /// <summary>Why these words may not be said, or none when they may.</summary>
    private string? FindWhyNot(string? words)
    {
        if (string.IsNullOrWhiteSpace(words)) return MessageText.Template(SpeakingToolMessage.Blank);

        // One letter can carry any number of accents, so a very long text is counted as it is stored.
        var letters = words.Length > MostStored ? words.Length : new StringInfo(words).LengthInTextElements;
        if (letters > MostLetters)
        {
            var tooMany = new TooManyLettersHoles(letters, MostLetters);
            return MessageText.Format(SpeakingToolMessage.TooManyLetters, tooMany);
        }

        if (words.AsSpan().ContainsAny('<', '>')) return MessageText.Template(SpeakingToolMessage.Markup);
        if (words.Contains("[[", StringComparison.Ordinal)) return MessageText.Template(SpeakingToolMessage.SoundCodes);
        return HoldsWhatCantBeSaid(words) ? MessageText.Template(SpeakingToolMessage.ControlCharacter) : null;
    }

    /// <summary>
    /// Whether a character among these would break the line, or can't be written in the markup Azure's voice is asked
    /// with.
    /// </summary>
    private static bool HoldsWhatCantBeSaid(string words)
    {
        for (int at = 0; at < words.Length; at++)
        {
            // Two halves that belong together are one character, such as a smile. Only a half on its own can't be said.
            if (char.IsSurrogatePair(words, at))
                at++;
            else if (char.IsControl(words[at]) || !XmlConvert.IsXmlChar(words[at]))
                return true;
        }

        return false;
    }
}
