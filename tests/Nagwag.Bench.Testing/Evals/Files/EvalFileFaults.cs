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
            if (IsNull(conversation))
            {
                yield return At(here, EvalFileText.NullInAList);
                continue;
            }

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

        if (id == EvalFile.All) yield return At(place, EvalFileText.IdMeansAll);
        if (id == EvalFile.Trial) yield return At(place, EvalFileText.IdMeansTrial);

        if (used.Add(id)) yield break;
        var twice = new IdUsedTwiceHoles(id);
        yield return new FaultOfMeaningHoles(place, MessageText.Format(EvalFileText.IdUsedTwice, twice));
    }

    /// <summary>
    /// What is wrong with one turn: a null, nothing typed, facts it can't name or can't meet, or a criterion to no use.
    /// </summary>
    private static IEnumerable<FaultOfMeaningHoles> FindInTurn(EvalTurn turn, string place)
    {
        if (IsNull(turn))
        {
            yield return At(place, EvalFileText.NullInAList);
            yield break;
        }

        if (string.IsNullOrWhiteSpace(turn.Says)) yield return At($"{place}.ask", EvalFileText.EmptyTurn);
        foreach (var fault in FindNulls(turn.Calls, $"{place}.calls").Concat(FindNulls(turn.Head, $"{place}.head")))
            yield return fault;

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
        if (turn.Facts.Contains(FactName.ReadPresence) && turn.Facts.Contains(FactName.NoTool))
            yield return At(facts, EvalFileText.ReadAndNoTool);

        foreach (var fault in FindInPhotos(turn, place))
            yield return fault;
        foreach (var fault in FindInQuotes(turn.Quotes, $"{place}.quotes"))
            yield return fault;
        foreach (var fault in FindInCriteria(turn.Criteria, $"{place}.criteria"))
            yield return fault;
    }

    /// <summary>
    /// What is wrong with the photos a turn wants: fewer than none, a fact that rules them out, or 'people unknown'
    /// with no reading to go by.
    /// </summary>
    private static IEnumerable<FaultOfMeaningHoles> FindInPhotos(EvalTurn turn, string place)
    {
        var facts = $"{place}.facts";
        var (photoOnce, viewOnce) = (turn.Facts.Contains(FactName.PhotoOnce), turn.Facts.Contains(FactName.ViewOnce));
        var once = photoOnce || viewOnce;

        if (turn.Photos < 0) yield return At($"{place}.photos", EvalFileText.PhotosBelowNone);
        if (turn.Photos > 0 && turn.Facts.Contains(FactName.NoPicture))
            yield return At(facts, EvalFileText.PhotoAndNoPicture);
        if ((turn.Photos > 0 || once) && turn.Facts.Contains(FactName.NoTool))
            yield return At(facts, EvalFileText.PhotoAndNoTool);
        if (turn.Photos > 1 && once) yield return At(facts, EvalFileText.PhotosAndOnce);
        if (photoOnce && viewOnce) yield return At(facts, EvalFileText.PhotoOnceAndViewOnce);
        if (turn.Facts.Contains(FactName.PeopleUnknown) && !(viewOnce && turn.Photos > 0))
            yield return At(facts, EvalFileText.PeopleUnknownWithNoReading);
    }

    /// <summary>What is wrong with a turn's quotes: a null, or a blank one, which any answer would hold.</summary>
    private static IEnumerable<FaultOfMeaningHoles> FindInQuotes(IReadOnlyList<string> quotes, string place) =>
        FindNulls(quotes, place).Concat(quotes.Index()
            .Where(one => !IsNull(one.Item) && string.IsNullOrWhiteSpace(one.Item))
            .Select(one => At($"{place}[{one.Index}]", EvalFileText.EmptyQuote)));

    /// <summary>
    /// What is wrong with a turn's criteria: a null, one with no words, or one that was there before, which would be
    /// paid for twice.
    /// </summary>
    private static IEnumerable<FaultOfMeaningHoles> FindInCriteria(IReadOnlyList<string> criteria, string place)
    {
        foreach (var fault in FindNulls(criteria, place))
            yield return fault;

        HashSet<string> before = [];
        foreach (var (at, criterion) in criteria.Index().Where(one => !IsNull(one.Item)))
        {
            if (string.IsNullOrWhiteSpace(criterion)) yield return At($"{place}[{at}]", EvalFileText.EmptyCriterion);
            if (!before.Add(criterion)) yield return At($"{place}[{at}]", EvalFileText.CriterionTwice);
        }
    }

    /// <summary>Every place in this list that holds a null.</summary>
    private static IEnumerable<FaultOfMeaningHoles> FindNulls<T>(IReadOnlyList<T> list, string place) where T : class =>
        list.Index().Where(one => IsNull(one.Item))
            .Select(one => At($"{place}[{one.Index}]", EvalFileText.NullInAList));

    /// <summary>Whether this is a null, which the serializer lets into a list whose type says it holds none.</summary>
    private static bool IsNull(object? one) => one is null;

    /// <summary>A fault whose reason is the same wherever it stands.</summary>
    private static FaultOfMeaningHoles At(string place, EvalFileText reason) =>
        new(place, MessageText.Format(reason));
}
