using System.Text.Json;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Kept;
using Nagwag.Bench.Checks.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Judging.Files;
using Nagwag.Bench.Testing;
using Nagwag.Bench.Testing.Evals.Files;
using Nagwag.Bench.Testing.Messages.Holes.Files;

namespace Nagwag.Bench.Checks.Judging.Trial.Files;

/// <summary>
/// Reads the judge's trial, and refuses a wrong one at its first fault, saying where it is and what is wrong.
/// </summary>
public static class TrialFileReader
{
    /// <summary>Where the examples are in the file.</summary>
    private const string Examples = "$.examples";

    /// <summary>Where the bench's own trial is, in the command line's folder, beside the eval it goes with.</summary>
    private static readonly string BenchFile = Path.Combine("agents", "bench", "bench.judge.json");

    /// <summary>The bench's own trial, as it stands in the repository, held against this eval.</summary>
    public static TrialFile ReadBench(EvalFile eval) =>
        Read(File.ReadAllText(BenchProgram.PathOf(BenchFile)), eval);

    /// <summary>
    /// The trial this text holds. It must try the judge on what this eval asks, all of it and nothing else.
    /// </summary>
    public static TrialFile Read(string json, EvalFile eval)
    {
        var trial = Deserialize(json);
        if (FindFirst(trial, eval) is { } fault)
            throw new EvalFileException(MessageText.Format(TrialFileText.FaultOfMeaning, fault));

        return trial;
    }

    /// <summary>The records the text spells, before anyone looks at what they mean.</summary>
    private static TrialFile Deserialize(string json)
    {
        try
        {
            return StrictJson.Read<TrialFile>(json);
        }
        // A null in a list is found after the text was read, so its place is known and its line isn't.
        catch (JsonException wrong) when (wrong.LineNumber is null)
        {
            var fault = new FaultOfMeaningHoles(wrong.Path ?? "$", wrong.Message);
            throw new EvalFileException(MessageText.Format(TrialFileText.FaultOfMeaning, fault), wrong);
        }
        catch (JsonException wrong)
        {
            var fault = FaultOfShapeHoles.Of(wrong);
            throw new EvalFileException(MessageText.Format(TrialFileText.FaultOfShape, fault), wrong);
        }
    }

    /// <summary>The first thing that would leave the judge untried, or tried on what it is never asked.</summary>
    private static FaultOfMeaningHoles? FindFirst(TrialFile trial, EvalFile eval)
    {
        foreach (var (at, example) in trial.Examples.Index())
        {
            var asked = eval.Find(example.Conversation)?.FindCriteria() ?? [];
            if (asked.Contains(example.Criterion)) continue;

            var notAsked = new CriterionNotAskedHoles(example.Conversation);
            return new FaultOfMeaningHoles($"{Examples}[{at}].criterion",
                MessageText.Format(TrialFileText.CriterionNotAsked, notAsked));
        }

        var weak = trial.Examples.Where(example => !example.Met).Select(example => example.Criterion).ToHashSet();
        var untried = eval.Conversations.SelectMany(conversation => conversation.FindCriteria())
            .FirstOrDefault(criterion => !weak.Contains(criterion));
        if (untried is not null)
        {
            var noWeak = new NoWeakAnswerHoles(untried);
            return new FaultOfMeaningHoles(Examples, MessageText.Format(TrialFileText.NoWeakAnswer, noWeak));
        }

        return trial.Examples.Any(example => example.Met)
            ? null
            : new FaultOfMeaningHoles(Examples, MessageText.Format(TrialFileText.NoGoodAnswer));
    }
}
