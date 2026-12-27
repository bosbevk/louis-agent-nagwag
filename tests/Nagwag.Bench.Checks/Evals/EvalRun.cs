using LouisAgent.Core.Usage.Records;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Evals.Records.Plays;
using Nagwag.Bench.Checks.Evals.Replay;
using Nagwag.Bench.Checks.Evals.Stops;
using Nagwag.Bench.Checks.Kept;
using Nagwag.Bench.Testing.Evals;
using Nagwag.Bench.Testing.Eye;

namespace Nagwag.Bench.Checks.Evals;

/// <summary>
/// Plays conversations, each as often as it asks for, every play in a new chat with a pretend Eye of its own, and tells
/// how often each went right. A play that can't be measured ends the whole run, and is counted as no pass and no fail.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0134-an-eval-is-one-file-of-conversations.md">the framework's ADR 0134: an eval is one file of conversations</seealso>
public sealed class EvalRun(LiveBench bench, TextWriter screen)
{
    /// <summary>
    /// The most a run of one conversation may spend, in US dollars. It is several times what ten plays cost, so only a
    /// run that goes wrong meets it.
    /// </summary>
    public const decimal MostUsdForOne = 0.04m;

    /// <summary>
    /// The most a run of several may spend, all of them together, in US dollars.
    /// </summary>
    public const decimal MostUsdForSet = 0.20m;

    private readonly EvalReport _report = new(screen);

    /// <summary>
    /// Plays these conversations, keeps the run in its file after every play, and gives it back. Once this stop comes
    /// nothing more is asked, and the run ends with what it has.
    /// </summary>
    public async Task<EvalRunRecord> RunAsync(IReadOnlyList<EvalConversation> conversations,
        CancellationToken stopping = default)
    {
        var run = EvalRunRecord.Of(conversations, TimeProvider.System.GetUtcNow());
        // Saved before anything is asked: a folder that can't be written to is found while nothing is spent.
        var file = new RunFile<EvalRunRecord>(EvalsSettings.Folder, run);
        run = file.Save(run);

        using var spent = UsageScope.Begin(host: EvalsSettings.Name);
        // One limit for them all, so what the first conversations cost counts for the last.
        var limit = new SpendingLimit(spent, conversations.Count > 1 ? MostUsdForSet : MostUsdForOne);
        foreach (var conversation in conversations.SelectMany(asked => Enumerable.Repeat(asked, asked.Repeats)))
        {
            if (run.Stopped is not null) break;

            run = await PlayOnceAsync(run, conversation, limit, stopping);
            if (spent.Records.Count > 0)
                run = run with
                {
                    Usage = spent.Total(),
                    PromptHash = spent.Records[0].PromptHash
                };
            run = file.Save(run with { FailedRequests = limit.Failed });
        }

        _report.TellEnd(run, spent.Records, file);
        return run;
    }

    /// <summary>The run with one more play of this conversation in it, or with why there is none.</summary>
    private async Task<EvalRunRecord> PlayOnceAsync(EvalRunRecord run, EvalConversation conversation,
        SpendingLimit limit, CancellationToken stopping)
    {
        try
        {
            // A stop may have come since the last play, when the agent's host wasn't up to hear it.
            stopping.ThrowIfCancellationRequested();
            IReadOnlyList<PlayedTurn> played = [];
            var playsBefore = run.Find(conversation.Id).Plays.Count;
            await using (var eye = await PretendEye.StartAsync(conversation.Scene))
                await bench.RunAsync(eye, async (player, context, ending) =>
                {
                    run = run with
                    {
                        Provider = context.Llm.Provider,
                        Model = context.Llm.Model,
                        Thinking = context.Llm.ResolveEffort(),
                        ShownIn = context.Display
                    };
                    if (run.Measured == 0) _report.TellStart(run, limit);
                    if (playsBefore == 0) _report.TellConversation(run.Find(conversation.Id));

                    using var _ = UsageScope.Begin(session: $"{conversation.Id}-{playsBefore + 1}", check: limit);
                    // What this play is answered is kept, so it can be played back later for nothing.
                    using var recording = Recordings.Record(run, conversation.Id, playsBefore + 1);
                    played = await player.PlayAsync(conversation, ending);
                }, picturesGoToClaude: conversation.Picture is not null, stopping);

            run = run.With(conversation.Id, EvalPlay.Of(conversation, played));
            _report.TellLastPlay(run.Find(conversation.Id));
        }
        // Whatever broke the play, it says nothing about how well the model does the job, and what was measured and
        // paid for before it still counts.
        catch (Exception broken)
        {
            run = run with { Stopped = StopReason.Of(broken, run.Model, run.ShownIn, limit, stopping) };
        }

        return run;
    }
}
