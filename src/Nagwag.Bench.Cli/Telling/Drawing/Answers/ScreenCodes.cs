namespace Nagwag.Bench.Cli.Telling.Drawing.Answers;

/// <summary>Reads the codes for the terminal that stand between the framework's words.</summary>
internal static class ScreenCodes
{
    /// <summary>Where the code that begins here ends: after its first letter, as in "\e[36m".</summary>
    public static int FindEnd(string text, int at)
    {
        while (at < text.Length && !char.IsAsciiLetter(text[at])) at++;
        return Math.Min(at + 1, text.Length);
    }

    /// <summary>Where the first letter stands that is no code; the end when there is none.</summary>
    public static int FindWords(string text)
    {
        var at = 0;
        while (at < text.Length && text[at] is '\r' or '\e') at = text[at] is '\e' ? FindEnd(text, at) : at + 1;
        return at;
    }

    /// <summary>The one of our colours that means the same as this one of the framework's sixteen.</summary>
    public static string FindInk(string code) => code switch
    {
        "\e[36m" => ChatColours.Helper,
        "\e[90m" => ChatColours.Quiet,
        "\e[33m" or "\e[31m" => ChatColours.Unsure,
        _ => ChatColours.Said
    };
}
