using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Bench.Cli.Messages.Keeping.Events;
using Nagwag.Bench.Cli.Messages.Keeping.Events.Holes.Passing;

namespace Nagwag.Bench.Cli.Photos.Keeping.Passing;

/// <summary>The passes of an event in one line, for the AI the person talks to.</summary>
internal static class PassWords
{
    /// <summary>How many passes are told one by one, the newest of them.</summary>
    private const int MostTold = 10;

    /// <summary>How often somebody passed, and when and which way each time; none when nobody can say or did.</summary>
    /// <param name="passes">The passes, the oldest first; none when nothing looked for people.</param>
    /// <param name="tellTime">Writes the time of day as the person's clock had it.</param>
    public static string? Tell(IReadOnlyList<Pass>? passes, Func<DateTimeOffset, string> tellTime)
    {
        if (passes is null or { Count: 0 }) return null;

        var most = new PeopleAtOnceHoles(passes.Max(pass => pass.MostAtOnce));
        var atOnce = MessageText.Format(EventPassText.AtOnce, most);
        var told = passes.Index().TakeLast(MostTold).Select(one => TellOne(one.Index + 1, one.Item, tellTime));
        var all = new PassesHoles(passes.Count, (int)Passes.LongestUnseen.TotalSeconds,
            most.People == 1 ? MessageText.Format(EventPassText.MayBeTheSame) : atOnce, string.Join("; ", told));
        return MessageText.Format(EventPassText.Passes, all);
    }

    private static string TellOne(int number, Pass pass, Func<DateTimeOffset, string> tellTime)
    {
        var way = MessageText.Format(pass.Way switch
        {
            PassWay.ToTheLeft => EventPassText.ToTheLeft,
            PassWay.ToTheRight => EventPassText.ToTheRight,
            PassWay.LeftAndBack => EventPassText.LeftAndBack,
            PassWay.RightAndBack => EventPassText.RightAndBack,
            PassWay.Neither => EventPassText.Neither,
            _ => EventPassText.NotKnown
        });
        var one = new OnePassHoles(number, tellTime(pass.From), tellTime(pass.Until), way, pass.First.Wire(),
            pass.Last.Wire());
        return MessageText.Format(EventPassText.One, one);
    }
}
