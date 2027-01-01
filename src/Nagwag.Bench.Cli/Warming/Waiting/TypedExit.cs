using System.Text;
using Nagwag.Bench.Cli.Typing;
using Nagwag.Bench.Cli.Typing.Words;

namespace Nagwag.Bench.Cli.Warming.Waiting;

/// <summary>
/// Hears the word exit at the keyboard before the chat is there to read a line. Any other line typed then is lost.
/// </summary>
/// <param name="nextKey">The next key's letter; none when no key waits.</param>
internal sealed class TypedExit(Func<char?> nextKey)
{
    private readonly StringBuilder _line = new();

    /// <summary>The one at this program's keyboard. Lines that come from a file are left for the chat.</summary>
    public static TypedExit AtConsole() => new(() =>
        !Console.IsInputRedirected && Console.KeyAvailable ? Console.ReadKey(intercept: true).KeyChar : null);

    /// <summary>Takes the keys that wait, and says whether they ended a line that says exit.</summary>
    public bool WasTyped()
    {
        while (nextKey() is { } letter)
        {
            switch (letter)
            {
                case '\r' or '\n':
                    var line = _line.ToString();
                    _line.Clear();
                    if (LineWords.Find(line) is ChatWord.Exit) return true;
                    break;
                case '\b':
                    if (_line.Length > 0) _line.Length--;
                    break;
                default:
                    // An arrow or another key without a letter is no part of the word.
                    if (!char.IsControl(letter)) _line.Append(letter);
                    break;
            }
        }

        return false;
    }
}
