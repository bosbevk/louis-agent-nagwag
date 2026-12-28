using LouisAgent.Choices;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Bench.Cli.Typing;

/// <summary>
/// The lines a person types, each looked at before the chat gets it. While the Eye is away none runs, and once another
/// Eye answers than the one the chat opened with they end.
/// </summary>
/// <remarks>
/// Decorator over the console's own reader. Every question, order and answer reaches the framework's chat through that
/// reader, and the chat offers a program no other place to step in, so this is the one spot to hold a line back.
/// </remarks>
/// <param name="typed">Where the person types. It stays its owner's to close.</param>
/// <param name="opening">The read of the Eye's health the chat opened with.</param>
/// <param name="readHealth">Reads the Eye's health now.</param>
/// <param name="answers">What happens for a line that never reaches the AI.</param>
/// <seealso href="https://refactoring.guru/design-patterns/decorator">Decorator</seealso>
internal sealed class TypedLines(TextReader typed, HealthRead opening, Func<Task<HealthRead>> readHealth,
    ITypedAnswers answers) : TextReader
{
    /// <summary>
    /// A line with nothing on it. The chat asks again for one at its prompt, and takes it for a no at a question.
    /// </summary>
    private const string Nothing = "";

    private bool _wasAsked;

    /// <summary>What happens once, as the chat waits for its first line, so when it is open.</summary>
    public Action WhenFirstAsked { get; init; } = () => { };

    /// <summary>Whether the lines ended because another Eye answers now.</summary>
    public bool HasEnded { get; private set; }

    /// <summary>The next line for the chat; none once the person's input has ended, or the Eye changed.</summary>
    public override string? ReadLine()
    {
        if (!_wasAsked) WhenFirstAsked();
        _wasAsked = true;

        if (HasEnded || typed.ReadLine() is not { } line) return null;
        if (string.IsNullOrWhiteSpace(line)) return line;

        // Before the look at the Eye, which can take seconds: leaving and asking for quiet need no Eye at all.
        return SettingChoice.TryParse<ChatWord>(line, out var word) && word is { } known
            ? Obey(known, line)
            : LookAtTheEye(line);
    }

    /// <summary>Does what one of the program's own words says. The AI never gets any of them.</summary>
    private string Obey(ChatWord word, string line)
    {
        switch (word)
        {
            case ChatWord.Quiet:
                answers.Quiet();
                return Nothing;
            case ChatWord.Listen:
                answers.Listen();
                return Nothing;
            default:
                return line;
        }
    }

    /// <summary>Lets the line through only to the Eye the chat opened with.</summary>
    private string? LookAtTheEye(string line)
    {
        // The chat's own read blocks its thread too, so there is nothing to await for.
        var now = readHealth().GetAwaiter().GetResult();
        if (now.IsSameEyeAs(opening)) return line;

        // One that was read at the opening and can't be now is only away. It may be back in a moment.
        if (opening.Health is not null && now.Health is null)
        {
            answers.SayEyeIsAway();
            return Nothing;
        }

        HasEnded = true;
        if (opening.Health is not null) answers.SayAnotherEye();
        return null;
    }
}
