using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Evals.Stops;
using Nagwag.Bench.Checks.Judging.Runs;
using Nagwag.Bench.Checks.Judging.Trial;
using Nagwag.Bench.Checks.Looks;
using Nagwag.Bench.Checks.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Sets;
using Nagwag.Bench.Checks.Scenes;
using Nagwag.Bench.Testing.Evals;
using Nagwag.Bench.Testing.Evals.Files;

namespace Nagwag.Bench.Checks.Evals;

/// <summary>What a person asked to have played, by the words they typed after the command.</summary>
/// <param name="Conversations">The conversations to play.</param>
/// <param name="WhyNone">Why there are none, in words for the person.</param>
public sealed record AskedEvals(IReadOnlyList<EvalConversation> Conversations, string? WhyNone = null)
{
    /// <summary>
    /// The conversations these words ask for, out of the bench's own eval. Without an id or that one word for all of
    /// them there are none, since each costs money.
    /// </summary>
    public static AskedEvals From(IReadOnlyList<string> words)
    {
        EvalFile file;
        try
        {
            file = EvalFileReader.ReadBench();
        }
        catch (EvalFileException wrong)
        {
            return new AskedEvals([], wrong.Message);
        }

        return words switch
        {
            [EvalFile.All] => new AskedEvals(file.Conversations),
            [var id] when file.Find(id) is { } conversation => new AskedEvals([conversation]),
            [var id] => new AskedEvals([], TellUnknown(id, file)),
            _ => new AskedEvals([], TellHowToRun(file))
        };
    }

    /// <summary>What a person can type, what each may cost, and the ids there are in this eval.</summary>
    public static string TellHowToRun(EvalFile file)
    {
        var how = new HowToRunHoles(SpendingLimit.InDollars(EvalRun.MostUsdForOne),
            SpendingLimit.InDollars(EvalRun.MostUsdForSet), SpendingLimit.InDollars(JudgeTrial.MostUsdForAll),
            SpendingLimit.InDollars(JudgeTrial.MostUsdForOne), SpendingLimit.InDollars(JudgeRun.MostUsd),
            SpendingLimit.InDollars(LooksTry.MostUsd), SpendingLimit.InDollars(TrialPlan.EachForm.MostUsd),
            SpendingLimit.InDollars(TrialPlan.MostUsdForPair), Listed(file));
        return MessageText.Format(ChecksUserText.HowToRun, how);
    }

    /// <summary>No conversation goes by this id, and these do.</summary>
    public static string TellUnknown(string id, EvalFile file)
    {
        var unknown = new NoSuchConversationHoles(id, Listed(file));
        return MessageText.Format(ChecksUserText.NoSuchConversation, unknown);
    }

    /// <summary>The ids in the file, each on a line of its own.</summary>
    private static string Listed(EvalFile file) =>
        string.Join("\n  ", file.Conversations.Select(conversation => conversation.Id));
}
