using System.Text.Json;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Evals.Records.Plays;
using Nagwag.Bench.Checks.Judging.Marks;
using Nagwag.Bench.Checks.Kept;
using Nagwag.Bench.Checks.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Judged.Refusals;
using Nagwag.Bench.Testing.Evals;
using Nagwag.Bench.Testing.Evals.Files;

namespace Nagwag.Bench.Checks.Judging.Runs.Plays;

/// <summary>
/// The plays of one conversation that the judge marks: the first ones of a kept run, whatever they came to.
/// </summary>
/// <param name="Conversation">The conversation as the eval file has it now, with what the judge is asked of it.</param>
/// <param name="File">The run's file.</param>
/// <param name="Plays">The plays, in the order they were played.</param>
public sealed record KeptPlays(EvalConversation Conversation, string File, IReadOnlyList<EvalPlay> Plays)
{
    /// <summary>
    /// How many plays the judge marks. Nearly every habit shows in this many, and each one more costs as much again.
    /// </summary>
    public const int Wanted = 3;

    /// <summary>
    /// The plays of this conversation in the newest run in this folder that was of it or of them all. It throws a
    /// <see cref="NoPlaysException"/> when the judge can't mark them.
    /// </summary>
    public static KeptPlays Find(string folder, EvalConversation conversation)
    {
        var id = conversation.Id;
        if (KeptRuns.FindNewest(folder, id, EvalFile.All) is not { } file)
        {
            var noRun = new NoRunKeptHoles(id, folder);
            throw new NoPlaysException(MessageText.Format(JudgedUserText.NoRunKept, noRun));
        }

        // An older run may have enough plays, but of an agent that was told other things.
        var plays = Read(file, id).Conversations.FirstOrDefault(kept => kept.Id == id)?.Plays ?? [];
        if (plays.Count < Wanted)
        {
            var tooFew = new TooFewPlaysHoles(id, Wanted, plays.Count, file);
            throw new NoPlaysException(MessageText.Format(JudgedUserText.TooFewPlays, tooFew));
        }

        var first = new KeptPlays(conversation, file, [.. plays.Take(Wanted)]);
        if (first.Plays.All(first.IsOfTheseWords)) return first;

        var other = new OtherTurnsHoles(id, file);
        throw new NoPlaysException(MessageText.Format(JudgedUserText.OtherTurns, other));
    }

    /// <summary>All the judge is asked of them, play by play.</summary>
    public IEnumerable<PlayQuestion> FindQuestions() =>
        from play in Plays.Index()
        from turn in Conversation.Turns.Index()
        from criterion in turn.Item.Criteria
        select AskOf(play.Item, play.Index + 1, turn.Index + 1, criterion);

    /// <summary>The run in this file, which was found for this conversation.</summary>
    private static EvalRunRecord Read(string file, string id)
    {
        try
        {
            return KeptRuns.Read<EvalRunRecord>(file);
        }
        catch (Exception wrong) when (wrong is JsonException or IOException or UnauthorizedAccessException)
        {
            var notRead = new RunNotReadHoles(id, file, wrong.Message);
            throw new NoPlaysException(MessageText.Format(JudgedUserText.RunNotRead, notRead), wrong);
        }
    }

    /// <summary>Whether what was typed in this play is what the conversation would type now, turn by turn.</summary>
    private bool IsOfTheseWords(EvalPlay play) =>
        play.Turns.Select(turn => turn.Says).SequenceEqual(Conversation.Turns.Select(turn => turn.Says));

    /// <summary>This criterion, asked of a turn of this play, both by their numbers from 1.</summary>
    private PlayQuestion AskOf(EvalPlay play, int number, int turn, string criterion)
    {
        var ask = new CriterionAsk($"{Conversation.Id}-{number}", criterion, Transcripts.Of(play, turn));
        return new PlayQuestion(number, turn, play.Passed, ask);
    }
}
