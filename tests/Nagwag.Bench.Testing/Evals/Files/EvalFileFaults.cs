using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Bench.Testing.Evals.Facts;
using Nagwag.Bench.Testing.Messages;
using Nagwag.Bench.Testing.Messages.Holes.Files;

namespace Nagwag.Bench.Testing.Evals.Files;

/// <summary>
/// Finds what is spelled right in an eval file and still can't be meant: what would prove nothing, or could never be
/// met.
/// </summary>
internal static class EvalFileFaults
{
    /// <summary>The first fault from the top of the file, with its place; none when the file can be used.</summary>
    public static FaultOfMeaningHoles? FindFirst(EvalFile file) => FindAll(file).FirstOrDefault();

    /// <summary>Every fault, in the order they stand in the file.</summary>
    private static IEnumerable<FaultOfMeaningHoles> FindAll(EvalFile file)
    {
        const string place = "$.conversations";
        if (file.Conversations.Count == 0) yield return At(place, EvalFileText.NoConversations);

        HashSet<string> used = [];
        foreach (var (at, conversation) in file.Conversations.Index())
        {
            var here = $"{place}[{at}]";
            foreach (var fault in FindInId(conversation.Id, $"{here}.id", used))
                yield return fault;
            if (conversation.Repeats < 1) yield return At($"{here}.repeats", EvalFileText.NoRepeats);
            if (conversation.Turns.Count == 0) yield return At($"{here}.turns", EvalFileText.NoTurns);

            foreach (var fault in conversation.Turns.Index().SelectMany(turn =>
                         FindInTurn(turn.Item, $"{here}.turns[{turn.Index}]")))
                yield return fault;
        }
    }

    /// <summary>What is wrong with an id, given those used before it, to which it is added.</summary>
    private static IEnumerable<FaultOfMeaningHoles> FindInId(string id, string place, HashSet<string> used)
    {
        // A plain list of letters, since a run's file must get the same name on every system.
        if (id.Length == 0 || !id.All(letter => char.IsAsciiLetterLower(letter) || char.IsAsciiDigit(letter)
                || letter == '-'))
        {
            var unsafeId = new NotAnIdHoles(id);
            yield return new FaultOfMeaningHoles(place, MessageText.Format(EvalFileText.NotAnId, unsafeId));
        }

        if (used.Add(id)) yield break;
        var twice = new IdUsedTwiceHoles(id);
        yield return new FaultOfMeaningHoles(place, MessageText.Format(EvalFileText.IdUsedTwice, twice));
    }

    /// <summary>What is wrong with one turn: nothing typed, or facts it can't name or can't meet.</summary>
    private static IEnumerable<FaultOfMeaningHoles> FindInTurn(EvalTurn turn, string place)
    {
        if (string.IsNullOrWhiteSpace(turn.Says)) yield return At($"{place}.ask", EvalFileText.EmptyTurn);

        var facts = $"{place}.facts";
        foreach (var fact in turn.Facts.Except(TurnFacts.Extras))
        {
            var always = new AlwaysMarkedHoles(fact.Wire());
            yield return new FaultOfMeaningHoles(facts, MessageText.Format(EvalFileText.AlwaysMarked, always));
        }

        var wantsPicture = turn.Facts.Contains(FactName.PictureFirst);
        if (wantsPicture && turn.Calls.Count == 0) yield return At(facts, EvalFileText.PictureBeforeNothing);
        if (wantsPicture && turn.Facts.Any(fact => fact is FactName.NoPicture or FactName.NoTool))
            yield return At(facts, EvalFileText.PictureAndNone);
        if (turn.Calls.Count > 0 && turn.Facts.Contains(FactName.NoTool))
            yield return At(facts, EvalFileText.CallAndNoTool);
    }

    /// <summary>A fault whose reason is the same wherever it stands.</summary>
    private static FaultOfMeaningHoles At(string place, EvalFileText reason) =>
        new(place, MessageText.Format(reason));
}
