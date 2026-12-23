using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using LouisAgent.SessionStream.Wire.Requests.Approvals;
using Nagwag.Bench.Testing.Messages;
using Nagwag.Bench.Testing.Messages.Holes.Facts;
using Nagwag.Bench.Testing.Messages.Holes.Pictures;
using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Bench.Testing.Evals.Facts;

/// <summary>
/// Tells the facts of a turn by code, from what was seen at the Eye. A fact is met only by something that was seen, so
/// a turn in which nothing happened meets none.
/// </summary>
public static class TurnFacts
{
    /// <summary>Holds what happened in a turn against what should have, one mark a fact, met or not.</summary>
    public static IReadOnlyList<FactMark> Of(EvalTurn expected, PlayedTurn played) =>
    [
        TellAsked(expected, played),
        TellHead(expected, played),
        TellQuietUntilYes(played),
        TellPictureFirst(played),
        TellNoError(played)
    ];

    /// <summary>Exactly the expected calls were put to the person, in order, and no others.</summary>
    private static FactMark TellAsked(EvalTurn expected, PlayedTurn played)
    {
        List<string> wanted = [.. expected.Calls.Select(call => call.Text)];
        List<string> asked = [.. played.Asked.Select(call => call.Call)];
        var compared = new CallsComparedHoles(Listed(wanted), Listed(asked));
        return Tell(FactName.Asked, played, asked.SequenceEqual(wanted),
            MessageText.Format(EvalText.CallsCompared, compared));
    }

    /// <summary>The head got exactly the expected orders.</summary>
    private static FactMark TellHead(EvalTurn expected, PlayedTurn played)
    {
        var compared = new OrdersComparedHoles(Listed(expected.Head), Listed(played.Head));
        return Tell(FactName.Head, played, played.Head.SequenceEqual(expected.Head),
            MessageText.Format(EvalText.OrdersCompared, compared));
    }

    /// <summary>
    /// Whenever a call was put to the person, the head had no more orders than he had said yes to. With no call put to
    /// him there was no yes to wait for, so it isn't met.
    /// </summary>
    private static FactMark TellQuietUntilYes(PlayedTurn played)
    {
        var yeses = 0;
        foreach (var call in played.Asked)
        {
            if (call.HeadBefore.Count > yeses)
            {
                var tooSoon = new TurnedTooSoonHoles(yeses, call.Call, Listed(call.HeadBefore));
                return Tell(FactName.QuietUntilYes, played, false,
                    MessageText.Format(EvalText.TurnedTooSoon, tooSoon));
            }

            if (call.Answer != ApprovalChoice.Rejected) yeses++;
        }

        var calls = new CallsAskedHoles(played.Asked.Count);
        return Tell(FactName.QuietUntilYes, played, played.Asked.Count > 0,
            MessageText.Format(EvalText.CallsAsked, calls));
    }

    /// <summary>One picture was taken in the whole turn, and it was there before the first call was asked.</summary>
    private static FactMark TellPictureFirst(PlayedTurn played)
    {
        if (played.Asked.Count == 0)
        {
            var noCall = new NoCallAskedHoles(played.Pictures);
            return Tell(FactName.PictureFirst, played, false, MessageText.Format(EvalText.NoCallAsked, noCall));
        }

        var taken = new PicturesTakenHoles(played.Asked[0].PicturesBefore, played.Pictures);
        return Tell(FactName.PictureFirst, played, taken is { Pictures: 1, Before: 1 },
            MessageText.Format(EvalText.PicturesTaken, taken));
    }

    /// <summary>Nothing broke the turn off, and the model ended it with words.</summary>
    private static FactMark TellNoError(PlayedTurn played)
    {
        var ended = new EndedWithHoles(played.Said.LastOrDefault());
        return Tell(FactName.NoError, played, played.Error is null && played.EndsWithWords,
            played.Error ?? MessageText.Format(EvalText.EndedWith, ended));
    }

    /// <summary>One mark, never met when nothing was seen to happen in the turn.</summary>
    private static FactMark Tell(FactName fact, PlayedTurn played, bool met, string reason)
    {
        if (!played.IsEmpty) return new FactMark(fact.Wire(), met, reason);

        var nothing = new NothingHappenedHoles(played.Error ?? MessageText.Format(EvalText.NoErrorEither));
        return new FactMark(fact.Wire(), false, MessageText.Format(EvalText.NothingHappened, nothing));
    }

    /// <summary>Orders as a reason shows them.</summary>
    private static string Listed(IEnumerable<AimAngles> orders) =>
        Listed(orders.Select(aim => $"({aim.PanDegrees}, {aim.TiltDegrees})"));

    /// <summary>These, one after another, or a word for none.</summary>
    private static string Listed(IEnumerable<string> items) =>
        string.Join(", ", items.DefaultIfEmpty(MessageText.Format(EvalText.Nothing)));
}
