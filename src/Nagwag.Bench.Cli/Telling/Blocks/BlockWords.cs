using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Bench.Cli.Messages.Awake.Blocks;
using Nagwag.Bench.Cli.Messages.Awake.Blocks.Holes;
using Nagwag.Bench.Cli.Telling.Drawing;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Movements.Waking.Words.Helpers;

namespace Nagwag.Bench.Cli.Telling.Blocks;

/// <summary>The words of one photo's lines, set so that what each helper found stands in one column.</summary>
/// <param name="clock">The person's own time of day.</param>
internal sealed class BlockWords(TimeProvider clock)
{
    private readonly NewsWords _times = new(clock);

    /// <summary>Which photo this is, with its time as the person reads it.</summary>
    public PhotoHead HeadOf(DateTimeOffset photoAt, int number) =>
        new(number, photoAt, _times.Time(photoAt, clock.GetLocalNow()));

    /// <summary>
    /// Who says that nobody is in the photo; none when there is more to say. Without the finder's word it never says
    /// that both agree, and an animal is news only when the model names one too.
    /// </summary>
    public static string? TellNobody(HelperFinding? finder, HelperFinding model) =>
        (finder?.Sees ?? HelperSight.CannotTell, model.Sees) switch
        {
            // The finder takes a bush for an animal now and then.
            (HelperSight.Nobody or HelperSight.OnlyAnAnimal, HelperSight.Nobody) or
                (HelperSight.Nobody, HelperSight.OnlyAnAnimal) => MessageText.Format(BlockUserText.BothSeeNobody),
            (HelperSight.CannotTell, HelperSight.Nobody or HelperSight.OnlyAnAnimal) =>
                MessageText.Format(BlockUserText.OnlyTheModelLooked),
            _ => null
        };

    /// <summary>The row of what this helper found.</summary>
    public static string TellFound(HelperFinding finding)
    {
        var row = new FoundRowHoles(finding.Who.Wire().PadRight(ChatRows.NameWidth), finding.Words);
        // The model's row always comes after the finder's.
        return MessageText.Format(
            finding.Who is HelperName.PersonFinder ? BlockUserText.FoundFirst : BlockUserText.FoundLast, row);
    }

    /// <summary>What the person is told of the photo, whoever says it.</summary>
    public static ChatText TellAnswer(AwakeNews news, string said)
    {
        var row = new AnswerRowHoles(said);
        var asks = news is { HasPhoto: true, Asks: true };
        return new ChatText(asks ? MessageText.Format(BlockUserText.AnswerWithPhoto, row) : said)
        {
            Voice = VoiceOf(news)
        };
    }

    /// <summary>How sure this is, or that it says what is wrong.</summary>
    public static ChatVoice VoiceOf(AwakeNews news) => news switch
    {
        { Why: NoLook.SeesAgain or NoLook.CreditBack } => ChatVoice.Sure,
        { Why: not null } => ChatVoice.Wrong,
        { IsUnsure: true } or { First.Sure: false } => ChatVoice.Unsure,
        _ => ChatVoice.Sure
    };
}
