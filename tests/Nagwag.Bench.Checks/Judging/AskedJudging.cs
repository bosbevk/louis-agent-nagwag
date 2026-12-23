using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Checks.Judging.Runs;
using Nagwag.Bench.Checks.Judging.Runs.Plays;
using Nagwag.Bench.Checks.Judging.Trial;
using Nagwag.Bench.Checks.Judging.Trial.Files;
using Nagwag.Bench.Checks.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Judged.Refusals;
using Nagwag.Bench.Checks.Messages.Holes.Judging;
using Nagwag.Bench.Testing.Evals.Files;

namespace Nagwag.Bench.Checks.Judging;

/// <summary>What a person asked to have judged, by the words they typed after the program's name.</summary>
/// <param name="Name">What the run's file is named for.</param>
/// <param name="Examples">The answers to try the judge on; none when it is to mark the agent.</param>
/// <param name="MostUsd">The most that may cost, in US dollars.</param>
/// <param name="WhyNone">Why there is nothing to judge, in words for the person.</param>
public sealed record AskedJudging(
    string Name,
    IReadOnlyList<TrialExample> Examples,
    decimal MostUsd,
    string? WhyNone = null)
{
    /// <summary>The command that has the judge asked.</summary>
    public const string Judge = "judge";

    /// <summary>The agent's own plays to mark; none when it is the judge that is tried.</summary>
    public KeptPlays? Plays { get; init; }

    /// <summary>
    /// What these words ask for: the answers of the bench's own trial, all of them or those that are asked what one
    /// conversation is, or that conversation's plays in its newest kept run.
    /// </summary>
    public static AskedJudging From(IReadOnlyList<string> args)
    {
        EvalFile eval;
        TrialFile trial;
        try
        {
            eval = EvalFileReader.ReadBench();
            trial = TrialFileReader.ReadBench(eval);
        }
        catch (EvalFileException wrong)
        {
            return None(wrong.Message);
        }

        return args switch
        {
            [Judge, EvalFile.Trial] =>
                new AskedJudging(EvalFile.Trial, trial.Examples, JudgeTrial.MostUsdForAll),
            [Judge, EvalFile.Trial, var id] => ForOne(id, eval, trial),
            [Judge, EvalFile.All] => None(MessageText.Format(JudgedUserText.AllWaits)),
            [Judge, var id] => ForPlays(id, eval),
            _ => None(AskedEvals.TellHowToRun(eval))
        };
    }

    /// <summary>The answers that are asked what this conversation is, whichever conversation they belong to.</summary>
    private static AskedJudging ForOne(string id, EvalFile eval, TrialFile trial)
    {
        HashSet<string> asked = [.. eval.Find(id)?.FindCriteria() ?? []];
        if (asked.Count == 0) return None(TellNothingToTry(id, eval));

        List<TrialExample> examples = [.. trial.Examples.Where(example => asked.Contains(example.Criterion))];
        return new AskedJudging($"{EvalFile.Trial}-{id}", examples, JudgeTrial.MostUsdForOne);
    }

    /// <summary>The first plays of this conversation in its newest kept run.</summary>
    private static AskedJudging ForPlays(string id, EvalFile eval)
    {
        if (eval.Find(id) is not { } conversation || !conversation.FindCriteria().Any())
        {
            var nothing = new NothingToJudgeHoles(id, ListJudged(eval));
            return None(MessageText.Format(JudgedUserText.NothingToJudge, nothing));
        }

        try
        {
            var plays = KeptPlays.Find(EvalsSettings.Folder, conversation);
            return new AskedJudging(id, [], JudgeRun.MostUsd) { Plays = plays };
        }
        catch (NoPlaysException none)
        {
            return None(none.Message);
        }
    }

    /// <summary>Nothing to have judged, for this reason.</summary>
    private static AskedJudging None(string why) => new("", [], 0, why);

    /// <summary>The judge is asked nothing about this conversation, and something about these.</summary>
    private static string TellNothingToTry(string id, EvalFile eval)
    {
        var nothing = new NothingToTryHoles(id, ListJudged(eval));
        return MessageText.Format(JudgeUserText.NothingToTry, nothing);
    }

    /// <summary>The conversations the judge is asked something about, each on a line of its own.</summary>
    private static string ListJudged(EvalFile eval) => string.Join("\n  ", eval.Conversations
        .Where(conversation => conversation.FindCriteria().Any()).Select(conversation => conversation.Id));
}
