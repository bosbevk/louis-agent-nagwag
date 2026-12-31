using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Bench.Cli.Messages.Awake.Blocks;
using Nagwag.Bench.Cli.Messages.Awake.Blocks.Holes;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Movements.Waking.Words.Helpers;

namespace Nagwag.Bench.Cli.Telling.Blocks;

/// <summary>The words of one photo's lines, set so that what each helper found stands in one column.</summary>
/// <param name="clock">The person's own time of day.</param>
internal sealed class BlockWords(TimeProvider clock)
{
    /// <summary>How wide a helper's name is with the room after it.</summary>
    private const int NameWidth = 16;

    private readonly NewsWords _times = new(clock);

    /// <summary>What stands above the lines of this photo.</summary>
    public PhotoHead HeadOf(DateTimeOffset photoAt, int number) =>
        new(number, Tell(BlockUserText.Head, photoAt, number));

    /// <summary>
    /// The whole photo in one line when nobody is in it; none when there is more to say. Without the finder's word it
    /// never says that both agree.
    /// </summary>
    public string? TellNobody(DateTimeOffset photoAt, int number, HelperFinding? finder, HelperFinding model) =>
        (finder?.Sees ?? HelperSight.CannotTell, model.Sees) switch
        {
            (HelperSight.Nobody, HelperSight.Nobody) => Tell(BlockUserText.BothSeeNobody, photoAt, number),
            (HelperSight.CannotTell, HelperSight.Nobody) => Tell(BlockUserText.OnlyTheModelLooked, photoAt, number),
            _ => null
        };

    /// <summary>The row of what this helper found.</summary>
    public static string TellFound(HelperFinding finding)
    {
        var row = new FoundRowHoles(finding.Who.Wire().PadRight(NameWidth), finding.Words);
        // The model's row always comes after the finder's.
        return MessageText.Format(
            finding.Who is HelperName.PersonFinder ? BlockUserText.FoundFirst : BlockUserText.FoundLast, row);
    }

    /// <summary>The row of the answer, by whoever gives it.</summary>
    public static string TellAnswer(AwakeNews news, string said)
    {
        var who = news.Said is null ? Answerer.Program : Answerer.Manager;
        var row = new AnswerRowHoles(who.Wire(), said);
        var asks = news is { HasPhoto: true, Asks: true };
        return MessageText.Format(asks ? BlockUserText.AnswerWithPhoto : BlockUserText.Answer, row);
    }

    private string Tell(BlockUserText text, DateTimeOffset photoAt, int number)
    {
        var head = new PhotoHeadHoles(_times.Time(photoAt, clock.GetLocalNow()), number);
        return MessageText.Format(text, head);
    }
}
