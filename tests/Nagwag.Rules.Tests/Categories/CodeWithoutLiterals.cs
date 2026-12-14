namespace Nagwag.Rules.Tests.Categories;

/// <summary>
/// A C# text with its comments and its string and char literals blanked, so a rule that looks for a call reads only
/// code. Every blanked character becomes a space and every line break stays, so a position still points at the same
/// place; an interpolated string is blanked whole, the code in its holes too.
/// </summary>
public sealed class CodeWithoutLiterals
{
    private readonly string _source;

    /// <summary>A reader over one text, which only Blank makes, for the one blanking it does.</summary>
    private CodeWithoutLiterals(string source) => _source = source;

    /// <summary>The text with its comments and literals blanked.</summary>
    public static string Blank(string source)
    {
        var reader = new CodeWithoutLiterals(source);
        char[] code = source.ToCharArray();
        int at = 0;
        while (at < source.Length)
        {
            int end = reader.FindEndOfLiteral(at);
            if (end == at)
            {
                at++;
                continue;
            }

            for (int blanked = at; blanked < end; blanked++)
                if (code[blanked] is not ('\n' or '\r'))
                    code[blanked] = ' ';
            at = end;
        }

        return new string(code);
    }

    /// <summary>Where the comment or literal that starts here ends, or here itself when none starts.</summary>
    private int FindEndOfLiteral(int at)
    {
        if (StartsWith(at, "//")) return FindEndOfLine(at);
        if (StartsWith(at, "/*")) return FindEndOfBlockComment(at);
        if (_source[at] == '\'') return FindEndOfChar(at + 1);

        return FindEndOfString(at);
    }

    /// <summary>
    /// Where the string that starts here ends, read from its prefix: a dollar for each brace that opens a hole, an
    /// at sign for a verbatim string, and three quotes or more for a raw one.
    /// </summary>
    private int FindEndOfString(int at)
    {
        int quote = at;
        bool verbatim = false;
        while (quote < _source.Length && _source[quote] is '$' or '@')
        {
            verbatim |= _source[quote] == '@';
            quote++;
        }

        if (quote == _source.Length || _source[quote] != '"') return at;

        int braces = quote - at - (verbatim ? 1 : 0);
        int quotes = CountRun(quote, '"');
        if (!verbatim && quotes >= 3) return FindEndOfRaw(quote + quotes, quotes, braces);

        return verbatim ? FindEndOfVerbatim(quote + 1, braces > 0) : FindEndOfRegular(quote + 1, braces > 0);
    }

    /// <summary>Where a regular string ends: past a backslash's escape, a doubled brace, and each hole.</summary>
    private int FindEndOfRegular(int at, bool interpolated)
    {
        while (at < _source.Length && _source[at] is not ('"' or '\n' or '\r'))
            at = (_source[at], interpolated) switch
            {
                ('\\', _) => at + 2,
                ('{', true) when StartsWith(at, "{{") => at + 2,
                ('{', true) => FindEndOfHole(at + 1, 1),
                _ => at + 1
            };

        return Math.Min(at + 1, _source.Length);
    }

    /// <summary>Where a verbatim string ends: past each doubled quote, doubled brace, and hole.</summary>
    private int FindEndOfVerbatim(int at, bool interpolated)
    {
        while (at < _source.Length && !(_source[at] == '"' && !StartsWith(at, "\"\"")))
            at = (_source[at], interpolated) switch
            {
                ('"', _) => at + 2,
                ('{', true) when StartsWith(at, "{{") => at + 2,
                ('{', true) => FindEndOfHole(at + 1, 1),
                _ => at + 1
            };

        return Math.Min(at + 1, _source.Length);
    }

    /// <summary>
    /// Where a raw string ends, at as many quotes as opened it. With dollars in front, a run of at least as many
    /// braces as dollars opens a hole, and a shorter run is text.
    /// </summary>
    private int FindEndOfRaw(int at, int quotes, int braces)
    {
        string closing = new('"', quotes);
        while (at < _source.Length && !StartsWith(at, closing))
        {
            int run = _source[at] == '{' && braces > 0 ? CountRun(at, '{') : 0;
            at = run >= braces && run > 0 ? FindEndOfHole(at + run, braces) : at + Math.Max(run, 1);
        }

        return Math.Min(at + quotes, _source.Length);
    }

    /// <summary>
    /// Where a hole of an interpolated string ends, past the closing braces it needs: its code may hold brackets
    /// of its own, and literals, which are skipped whole so a quote or a brace in them closes nothing.
    /// </summary>
    private int FindEndOfHole(int at, int closingBraces)
    {
        int depth = 0;
        while (at < _source.Length)
        {
            int end = FindEndOfLiteral(at);
            if (end > at)
            {
                at = end;
                continue;
            }

            char character = _source[at];
            if (character == '}' && depth == 0) return Math.Min(at + closingBraces, _source.Length);

            depth += character switch
            {
                '{' or '(' or '[' => 1,
                '}' or ')' or ']' => -1,
                _ => 0
            };
            at++;
        }

        return at;
    }

    /// <summary>Where a char literal ends, past a backslash's escape.</summary>
    private int FindEndOfChar(int at)
    {
        while (at < _source.Length && _source[at] is not ('\'' or '\n' or '\r'))
            at += _source[at] == '\\' ? 2 : 1;

        return Math.Min(at + 1, _source.Length);
    }

    /// <summary>Where a line comment ends: at its line break, which stays.</summary>
    private int FindEndOfLine(int at)
    {
        int end = _source.IndexOfAny(['\n', '\r'], at);

        return end < 0 ? _source.Length : end;
    }

    /// <summary>Where a block comment ends, past its closing star and slash.</summary>
    private int FindEndOfBlockComment(int at)
    {
        int end = _source.IndexOf("*/", at + 2, StringComparison.Ordinal);

        return end < 0 ? _source.Length : end + 2;
    }

    /// <summary>How many of the character stand in a row from here.</summary>
    private int CountRun(int at, char character)
    {
        int end = at;
        while (end < _source.Length && _source[end] == character) end++;

        return end - at;
    }

    /// <summary>Whether the text holds these characters from here.</summary>
    private bool StartsWith(int at, string text) =>
        string.CompareOrdinal(_source, at, text, 0, text.Length) == 0;
}
