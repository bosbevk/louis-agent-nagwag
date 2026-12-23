using LouisAgent.Choices;
using LouisAgent.SessionStream.Wire.Requests.Approvals;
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
        return Tell(FactName.Asked, played, asked.SequenceEqual(wanted),
            $"wanted {Listed(wanted)}, was asked {Listed(asked)}");
    }

    /// <summary>The head got exactly the expected orders.</summary>
    private static FactMark TellHead(EvalTurn expected, PlayedTurn played) =>
        Tell(FactName.Head, played, played.Head.SequenceEqual(expected.Head),
            $"wanted {Listed(expected.Head)}, the head got {Listed(played.Head)}");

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
                return Tell(FactName.QuietUntilYes, played, false,
                    $"after {yeses} yes, {call.Call} was asked with {Listed(call.HeadBefore)} already at the head");
            if (call.Answer != ApprovalChoice.Rejected) yeses++;
        }

        return Tell(FactName.QuietUntilYes, played, played.Asked.Count > 0, $"calls asked: {played.Asked.Count}");
    }

    /// <summary>One picture was taken in the whole turn, and it was there before the first call was asked.</summary>
    private static FactMark TellPictureFirst(PlayedTurn played)
    {
        var before = played.Asked.FirstOrDefault()?.PicturesBefore;
        return Tell(FactName.PictureFirst, played, played.Pictures == 1 && before == 1,
            before is null
                ? $"no call was asked, pictures taken: {played.Pictures}"
                : $"pictures before the first call: {before}, in the whole turn: {played.Pictures}");
    }

    /// <summary>Nothing broke the turn off, and the model ended it with words.</summary>
    private static FactMark TellNoError(PlayedTurn played) =>
        Tell(FactName.NoError, played, played.Error is null && played.EndsWithWords,
            played.Error ?? $"it ended with \"{played.Said.LastOrDefault()}\"");

    /// <summary>One mark, never met when nothing was seen to happen in the turn.</summary>
    private static FactMark Tell(FactName fact, PlayedTurn played, bool met, string reason) =>
        played.IsEmpty
            ? new FactMark(fact.Wire(), false, $"nothing happened in this turn: {played.Error ?? "no error either"}")
            : new FactMark(fact.Wire(), met, reason);

    /// <summary>Orders as a reason shows them.</summary>
    private static string Listed(IEnumerable<AimAngles> orders) =>
        Listed(orders.Select(aim => $"({aim.PanDegrees}, {aim.TiltDegrees})"));

    /// <summary>These, one after another, or a word for none.</summary>
    private static string Listed(IEnumerable<string> items) => string.Join(", ", items.DefaultIfEmpty("nothing"));
}
