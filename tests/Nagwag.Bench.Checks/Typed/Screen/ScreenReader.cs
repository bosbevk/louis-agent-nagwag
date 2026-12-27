using System.Text;

namespace Nagwag.Bench.Checks.Typed.Screen;

/// <summary>
/// Reads the command line's screen the way a person does, and knows when it waits for them: at its prompt for a line,
/// and at a question about a call.
/// </summary>
/// <param name="output">What the program writes.</param>
public sealed class ScreenReader(TextReader output)
{
    /// <summary>What the program writes, on a line of its own, when it waits for the next line.</summary>
    private const string Prompt = "You: ";

    /// <summary>
    /// What a question ends with when it waits for its answer: an act's, and that of a reading asked about beside one.
    /// </summary>
    private static readonly string[] Answers =
        ["? [y] yes, [n] no: ", "? [y] yes, [a] yes for this chat, [n] no: "];

    /// <summary>What a terminal's colour code starts with. It ends at its first letter.</summary>
    private const char Escape = '\e';

    private readonly char[] _next = new char[1];

    /// <summary>
    /// Reads until the program waits for the next line or closes its screen. Each question on the way is handed over
    /// to be answered, and the reading goes on after it.
    /// </summary>
    /// <param name="answer">Types the answer to the call this names, as the question writes it.</param>
    /// <param name="cancellationToken">Gives the reading up.</param>
    public async Task<ScreenTurn> ReadTurnAsync(Func<string, Task> answer, CancellationToken cancellationToken)
    {
        var shown = new StringBuilder();
        List<string> asked = [];
        while (await ReadShownAsync(cancellationToken) is { } next)
        {
            shown.Append(next);
            // A prompt and a question both end in a space, and neither ends its line.
            if (next != ' ') continue;

            var text = shown.ToString();
            var line = text[(text.LastIndexOf('\n') + 1)..];
            if (line == Prompt) return new ScreenTurn(text[..^Prompt.Length], asked, false);
            if (FindCall(line) is not { } call) continue;

            asked.Add(call);
            await answer(call);
            // On a person's own screen their Enter ends this line. The program never writes it.
            shown.Append('\n');
        }

        return new ScreenTurn(shown.ToString(), asked, true);
    }

    /// <summary>
    /// The call a question waits on, when this line is one. Nothing but the word that announces a reply ever stands
    /// before a question, so one further on is only the model's own words.
    /// </summary>
    private static string? FindCall(string line)
    {
        var said = line.StartsWith(ScreenTurn.Reply, StringComparison.Ordinal) ? line[ScreenTurn.Reply.Length..] : line;
        if (!said.StartsWith(ScreenTurn.Question, StringComparison.Ordinal)) return null;
        if (Answers.FirstOrDefault(end => said.EndsWith(end, StringComparison.Ordinal)) is not { } answers) return null;

        return said[ScreenTurn.Question.Length..^answers.Length].TrimEnd();
    }

    /// <summary>The next letter a person would see; none once the program closed its screen.</summary>
    private async Task<char?> ReadShownAsync(CancellationToken cancellationToken)
    {
        var inColour = false;
        while (await ReadNextAsync(cancellationToken) is { } next)
        {
            if (next == Escape) inColour = true;
            else if (inColour) inColour = !char.IsAsciiLetter(next);
            else if (next != '\r') return next;
        }

        return null;
    }

    /// <summary>The next character, whatever it is; none once there are no more.</summary>
    private async Task<char?> ReadNextAsync(CancellationToken cancellationToken)
    {
        // A read of another program's pipe can't always be called off, so the wait for it is.
        var read = output.ReadAsync(_next, cancellationToken).AsTask();
        return await read.WaitAsync(cancellationToken) > 0 ? _next[0] : null;
    }
}
