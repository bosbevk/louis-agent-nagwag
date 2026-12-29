using LouisAgent.Choices;
using LouisAgent.Core.Usage.Records;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Bench.Cli.Typing;

/// <summary>
/// The lines a person types, each looked at before the chat gets it. One for the AI gets what the watchman told before
/// it. While the Eye is away none runs, and once another Eye answers than the one the chat opened with they end.
/// </summary>
/// <remarks>
/// Decorator over the console's own reader. Every question, order and answer reaches the framework's chat through that
/// reader, and the chat offers a program no other place to step in, so this is the one spot to hold a line back or to
/// put something before it.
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

    /// <summary>Whether the last line went to the AI, whose answer then stands under any offer.</summary>
    private bool _wentOn;

    /// <summary>What happens once, as the chat waits for its first line, so when it is open.</summary>
    public Action WhenFirstAsked { get; init; } = () => { };

    /// <summary>Is told when the chat waits for a new line and when one came.</summary>
    public ChatPause Pause { get; init; } = new();

    /// <summary>Whether the lines ended because another Eye answers now.</summary>
    public bool HasEnded { get; private set; }

    /// <summary>
    /// Whether the chat asks for a new line and not for the answer to a question of its own. It opens a scope for the
    /// costs of each line it answers, and asks its questions inside that.
    /// </summary>
    private static bool IsAtThePrompt => UsageScope.Current is null;

    /// <summary>The next line for the chat; none once the person's input has ended, or the Eye changed.</summary>
    public override string? ReadLine()
    {
        if (!_wasAsked) WhenFirstAsked();
        _wasAsked = true;

        if (HasEnded || ReadTyped() is not { } line) return null;
        if (string.IsNullOrWhiteSpace(line)) return line;

        // Before the look at the Eye, which can take seconds: leaving and asking for quiet need no Eye at all.
        return FindWord(line) is { } word ? Obey(word, line) : PassOn(line);
    }

    /// <summary>
    /// The program's own word a line is, if it is one. A word that answers an offer may end in a full stop; one that
    /// ends the chat or stops it is typed bare.
    /// </summary>
    private static ChatWord? FindWord(string line)
    {
        var typedWord = line.Trim();
        var bare = typedWord.TrimEnd('.');
        if (!SettingChoice.TryParse<ChatWord>(bare, out var word) || word is not { } known) return null;

        return IsShowMe(known) || IsYes(known) || bare == typedWord ? known : null;
    }

    private static bool IsShowMe(ChatWord word) => word is ChatWord.ShowMe or ChatWord.WysMy;

    /// <summary>Whether the word is a yes, which counts only right after an offer.</summary>
    private static bool IsYes(ChatWord word) => word is ChatWord.Yes or ChatWord.Ja or ChatWord.Yeah or ChatWord.Yep
        or ChatWord.Yup or ChatWord.Sure or ChatWord.YesPlease or ChatWord.Yebo;

    /// <summary>Waits for what the person types next.</summary>
    private string? ReadTyped()
    {
        if (!IsAtThePrompt) return typed.ReadLine();

        if (_wentOn) answers.ForgetOffer();
        _wentOn = false;
        Pause.Begin();
        try
        {
            return typed.ReadLine();
        }
        finally
        {
            Pause.End();
        }
    }

    /// <summary>Does what one of the program's own words says. The AI gets one only if it means nothing.</summary>
    private string? Obey(ChatWord word, string line)
    {
        switch (word)
        {
            case ChatWord.Quiet:
                answers.Quiet();
                return Nothing;
            case ChatWord.Listen:
                answers.Listen();
                return Nothing;
            // Right after an offer the program opens its photo itself. Any other time the AI picks what the word means.
            case var answer when IsShowMe(answer) || IsYes(answer):
                return TryOpenPhoto(onlyJustOffered: true) ? Nothing : PassOn(line, answer);
            default:
                return line;
        }
    }

    /// <summary>Lets the line through only to the Eye the chat opened with.</summary>
    /// <param name="line">The line as it was typed.</param>
    /// <param name="answer">The word it is, when it is one that answers an offer.</param>
    private string? PassOn(string line, ChatWord? answer = null)
    {
        // The chat's own read blocks its thread too, so there is nothing to await for.
        var now = readHealth().GetAwaiter().GetResult();
        if (now.IsSameEyeAs(opening))
        {
            _wentOn = true;
            return IsForTheAi(line) ? answers.PutToldBefore(line) : line;
        }

        // One that was read at the opening and can't be now is only away. It may be back in a moment.
        if (opening.Health is not null && now.Health is null)
        {
            // A yes long after its offer means nothing by itself; "show me" still means the newest one.
            var opens = answer is { } word && IsShowMe(word) && TryOpenPhoto(onlyJustOffered: false);
            if (!opens) answers.SayEyeIsAway();
            return Nothing;
        }

        HasEnded = true;
        if (opening.Health is not null) answers.SayAnotherEye();
        return null;
    }

    /// <summary>
    /// Whether the AI reads this line. One typed at a question is its answer, and one that starts with a slash is a
    /// command of the chat's own.
    /// </summary>
    private static bool IsForTheAi(string line) => IsAtThePrompt && !line.TrimStart().StartsWith('/');

    /// <summary>
    /// Opens the photo of the offer a word answers, with nothing asked of the AI: the offer that was the last thing
    /// said, or with <paramref name="onlyJustOffered"/> off the newest one. A word typed at one of the chat's own
    /// questions never answers an offer.
    /// </summary>
    private bool TryOpenPhoto(bool onlyJustOffered) => IsAtThePrompt && answers.TryShowPhoto(onlyJustOffered);
}
