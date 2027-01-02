using System.Globalization;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.ModelView;

namespace Nagwag.Bench.Checks.Typed.Screen;

/// <summary>
/// What the command line wrote after one line was typed, up to where it waits for the next, and the calls it asked
/// about on the way.
/// </summary>
/// <param name="Text">All of it as a person sees it, without colours and without the prompt it ends at.</param>
/// <param name="Asked">Each call it asked about, as the question writes it, in order.</param>
/// <param name="HasEnded">Whether the program closed its screen, so there is no next line.</param>
public sealed record ScreenTurn(string Text, IReadOnlyList<string> Asked, bool HasEnded)
{
    /// <summary>How a question about a call starts.</summary>
    public const string Question = "  ? Run ";

    /// <summary>What the model's reply starts with, on a line that may go on with a call or a question.</summary>
    public const string Reply = "Orbi: ";

    /// <summary>What a line starts with that the program answers itself.</summary>
    private const char Command = '/';

    /// <summary>How the line about a call that runs, or got its answer, starts.</summary>
    private const string Call = "  > ";

    /// <summary>What stands before the word a call's result starts with.</summary>
    private const string BeforeResult = "    ";

    /// <summary>What a line starts with that the program says by itself, whatever was typed.</summary>
    private const string Star = "* ";

    /// <summary>Each way the chat says a call ended.</summary>
    private static readonly string[] Outcomes = ["done", "failed", "refused", "not run", "may have run"];

    /// <summary>How the chat starts the line about what broke a turn off.</summary>
    private const string Error = "Error: ";

    /// <summary>What the chat says, on a line of its own, in place of an answer when its model gave none.</summary>
    private static readonly string[] NotReached =
        [MessageText.Format(NowText.NotReached), MessageText.Format(NowText.NotReachedWatching)];

    /// <summary>
    /// The calls that ran or got a no, in order, each written as its question writes it. One nobody was asked about is
    /// among them too.
    /// </summary>
    public IReadOnlyList<string> Calls =>
    [
        .. Lines.Where(line => line.StartsWith(Call, StringComparison.Ordinal))
            .Select(line => line[Call.Length..].TrimEnd())
    ];

    /// <summary>The tools that were called, by the names the model knows them by, in order.</summary>
    public IReadOnlyList<string> Tools => [.. Calls.Select(call => call.Split(' ')[0])];

    /// <summary>
    /// Whether this is what the command line writes after this typed line. When it isn't, an earlier turn went on past
    /// something that only looked like the prompt.
    /// </summary>
    public bool IsReplyTo(string line) => line.StartsWith(Command)
        ? BelowTheWatch.StartsWith('\n') && Words.Length > 0
        : BelowTheWatch.StartsWith($"\n{Reply}", StringComparison.Ordinal);

    /// <summary>
    /// What was written in words. The lines the program writes about a call, and what the watch says between, are left
    /// out, so an angle in a question, a result or a time is never taken for something the model said.
    /// </summary>
    public string Words =>
        string.Join('\n', Lines.Where(line => !IsAboutACall(line) && !IsOfTheWatch(line))).Trim();

    /// <summary>
    /// Whether the chat broke the turn off, with an error or by saying that it couldn't reach its AI. What it writes
    /// after an error may come from the model's server, which can repeat the key, so such a turn's text is never shown.
    /// </summary>
    public bool HasFailed => Text.Split('\n').Any(line => line.StartsWith(Error, StringComparison.Ordinal)) ||
                             Lines.Any(line => NotReached.Contains(line.TrimEnd()));

    /// <summary>
    /// The text without what the watch said before the reply. A sensor may notice something just as a line is typed.
    /// </summary>
    private string BelowTheWatch
    {
        get
        {
            var lines = Text.Split('\n');
            List<string> above = [.. lines.TakeWhile(line => line.Length == 0 || IsOfTheWatch(line))];
            return above.Exists(IsOfTheWatch) ? $"\n{string.Join('\n', lines.Skip(above.Count))}" : Text;
        }
    }

    /// <summary>Whether the watch said this line by itself: a star, the time to the second and two blanks.</summary>
    private static bool IsOfTheWatch(string line) =>
        line.StartsWith(Star, StringComparison.Ordinal) &&
        line[Star.Length..].Split("  ") is [var time, _, ..] &&
        TimeOnly.TryParseExact(time, "HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    /// <summary>Every line of it, the first of a reply without the word that announces it.</summary>
    private IEnumerable<string> Lines => Text.Split('\n').Select(line =>
        line.StartsWith(Reply, StringComparison.Ordinal) ? line[Reply.Length..] : line);

    /// <summary>
    /// Whether the program wrote this line about a call: its question, that it runs, or its result, which is how the
    /// call ended and a colon, with the call between the two when several were open.
    /// </summary>
    private static bool IsAboutACall(string line)
    {
        if (line.StartsWith(Question, StringComparison.Ordinal)) return true;
        if (line.StartsWith(Call, StringComparison.Ordinal)) return true;
        if (!line.StartsWith(BeforeResult, StringComparison.Ordinal)) return false;

        var result = line[BeforeResult.Length..];
        return Outcomes.Any(outcome => result.StartsWith($"{outcome}: ", StringComparison.Ordinal)
                                       || result.StartsWith($"{outcome}, ", StringComparison.Ordinal));
    }
}
