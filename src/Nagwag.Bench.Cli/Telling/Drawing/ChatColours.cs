namespace Nagwag.Bench.Cli.Telling.Drawing;

/// <summary>
/// Every colour of the chat's own lines, in 24 bits, as the approved picture has them. Nothing else names one.
/// </summary>
/// <param name="isShown">Whether the screen shows colour at all. Without it every text stays as it is.</param>
/// <seealso href="https://learn.microsoft.com/windows/console/console-virtual-terminal-sequences">Microsoft: console virtual terminal sequences</seealso>
internal sealed class ChatColours(bool isShown)
{
    /// <summary>The time of a line and its mark, and what the chat asks a person with.</summary>
    public const string Time = "\e[1;38;2;127;224;168m";

    /// <summary>What a sensor noticed, and the signs in front of the helpers.</summary>
    public const string Quiet = "\e[38;2;143;137;184m";

    /// <summary>A helper's name.</summary>
    public const string Helper = "\e[1;38;2;146;130;255m";

    /// <summary>What a helper found.</summary>
    public const string Found = "\e[38;2;217;213;255m";

    /// <summary>What the Eye says and is sure of.</summary>
    public const string Said = "\e[38;2;255;255;255m";

    /// <summary>What the Eye isn't sure of, or what is wrong.</summary>
    public const string Unsure = "\e[38;2;255;207;112m";

    /// <summary>The time of a line that says what is wrong.</summary>
    public const string WrongTime = "\e[1;38;2;255;207;112m";

    /// <summary>The window's own background and letters while the chat is open.</summary>
    public const string OpenWindow = "\e]10;rgb:ff/ff/ff\e\\\e]11;rgb:11/0a/40\e\\";

    /// <summary>Gives the window back the letters and the background the person chose.</summary>
    public const string CloseWindow = "\e]110\e\\\e]111\e\\";

    private const string End = "\e[0m";

    /// <summary>These words in this colour.</summary>
    public string Put(string words, string colour) => isShown && words.Length > 0 ? $"{colour}{words}{End}" : words;
}
