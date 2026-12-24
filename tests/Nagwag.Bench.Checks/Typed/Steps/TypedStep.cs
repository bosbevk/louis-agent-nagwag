using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Typed.Misses;
using Nagwag.Bench.Checks.Typed.Screen;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Tools;

namespace Nagwag.Bench.Checks.Typed.Steps;

/// <summary>One line a person types, and what should come of it.</summary>
/// <param name="Line">What is typed.</param>
public sealed record TypedStep(string Line)
{
    /// <summary>The calls it should ask about, in any order, and the answer to each.</summary>
    public IReadOnlyList<TypedAnswer> Answers { get; init; } = [];

    /// <summary>The orders the head may get. Any one of these lists is right, and by default it gets none.</summary>
    public IReadOnlyList<IReadOnlyList<AimAngles>> Heads { get; init; } = [[]];

    /// <summary>The tools it must use.</summary>
    public IReadOnlyList<DeviceTool> Uses { get; init; } = [];

    /// <summary>The Eye's tools it must leave alone. The one that shows a photo is wrong on every line.</summary>
    public IReadOnlyList<DeviceTool> NeverUses { get; init; } = [];

    /// <summary>Of these at least one must be among its words, in any case. With none, any words will do.</summary>
    public IReadOnlyList<string> SaysOneOf { get; init; } = [];

    /// <summary>What the program itself must tell the person beside the chat, if anything.</summary>
    public string? Note { get; init; }

    /// <summary>
    /// The answer to this call, after these were asked about. There is none for a call nobody expected, or for one
    /// that was answered already.
    /// </summary>
    public TypedAnswer? FindAnswer(string call, IEnumerable<string> askedBefore) =>
        askedBefore.Contains(call) ? null : Answers.FirstOrDefault(answer => answer.Question == call);

    /// <summary>All that isn't as it should be, each in words; none when the line went right.</summary>
    /// <param name="turn">What the screen showed.</param>
    /// <param name="orders">What the head got.</param>
    /// <param name="wasNoted">Whether the program told the person what it must.</param>
    public IReadOnlyList<string> FindMisses(ScreenTurn turn, IReadOnlyList<AimAngles> orders, bool wasNoted) =>
    [
        .. FindWrongCalls(turn), .. FindWrongOrders(orders), .. FindWrongTools(turn),
        .. FindWrongWords(turn, wasNoted)
    ];

    /// <summary>What it asked about that nobody expected, and what it should have asked about and didn't.</summary>
    private IEnumerable<string> FindWrongCalls(ScreenTurn turn)
    {
        for (var at = 0; at < turn.Asked.Count; at++)
        {
            if (FindAnswer(turn.Asked[at], turn.Asked.Take(at)) is not null) continue;

            var unexpected = new UnexpectedCallHoles(turn.Asked[at]);
            yield return MessageText.Format(TypedUserText.UnexpectedCall, unexpected);
        }

        foreach (var answer in Answers.Where(answer => !answer.MayStayUnasked && !turn.Asked.Contains(answer.Question)))
        {
            var missing = new NeverAskedHoles(answer.Question);
            yield return MessageText.Format(TypedUserText.NeverAsked, missing);
        }
    }

    /// <summary>Whether the head got anything but one of the right lists of orders, in their order.</summary>
    private IEnumerable<string> FindWrongOrders(IReadOnlyList<AimAngles> orders)
    {
        if (Heads.Any(right => right.SequenceEqual(orders))) yield break;

        var wrong = new HeadWrongHoles(Describe(orders), string.Join(" or ", Heads.Select(Describe)));
        yield return MessageText.Format(TypedUserText.HeadWrong, wrong);
    }

    /// <summary>The tools it should have used and didn't, and those it should have left alone.</summary>
    private IEnumerable<string> FindWrongTools(ScreenTurn turn)
    {
        foreach (var tool in Uses.Select(NameOf).Except(turn.Tools))
        {
            var notUsed = new ToolNotUsedHoles(tool);
            yield return MessageText.Format(TypedUserText.ToolNotUsed, notUsed);
        }

        // A photo opens a window on the person's screen, and no line asks for one.
        foreach (var tool in NeverUses.Select(NameOf).Append(PhotoCall.Tool).Intersect(turn.Tools))
        {
            var notNeeded = new ToolNotNeededHoles(tool);
            yield return MessageText.Format(TypedUserText.ToolNotNeeded, notNeeded);
        }
    }

    /// <summary>Whether anything was said, whether it was the right thing, and whether the program spoke up.</summary>
    private IEnumerable<string> FindWrongWords(ScreenTurn turn, bool wasNoted)
    {
        var words = turn.Words;
        if (words.Length == 0) yield return MessageText.Format(TypedUserText.NothingSaid);
        else if (SaysOneOf.Count > 0 && !SaysOneOf.Any(one => words.Contains(one, StringComparison.OrdinalIgnoreCase)))
        {
            var notSaid = new NotSaidHoles(string.Join(", ", SaysOneOf.Select(one => $"\"{one}\"")));
            yield return MessageText.Format(TypedUserText.NotSaid, notSaid);
        }

        if (Note is not null && !wasNoted) yield return MessageText.Format(TypedUserText.NotNoted);
    }

    /// <summary>The name the model, and so the screen, knows this tool by.</summary>
    private static string NameOf(DeviceTool tool) => new EyeCall(tool).Written().Name;

    /// <summary>Orders as a person reads them.</summary>
    private static string Describe(IReadOnlyList<AimAngles> orders) => orders.Count == 0
        ? MessageText.Format(TypedUserText.NoOrder)
        : string.Join(", ", orders.Select(aim => $"({aim.PanDegrees}, {aim.TiltDegrees})"));
}
