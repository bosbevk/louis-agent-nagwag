using LouisAgent.Core.Usage.Records;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Evals.Stops;
using Nagwag.Bench.Testing.Evals;
using Nagwag.Bench.Testing.Eye;

namespace Nagwag.Bench.Checks.Evals;

/// <summary>
/// Plays one conversation ten times, each in a new chat with a pretend Eye of its own, and tells how often it went
/// right. A play that can't be measured ends the run, and is counted as no pass and no fail.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0134-an-eval-is-one-file-of-conversations.md">the framework's ADR 0134: an eval is one file of conversations</seealso>
public sealed class EvalRun(LiveBench bench, TextWriter screen)
{
    /// <summary>
    /// How often a conversation is played. A model answers differently each time, so once would say little.
    /// </summary>
    public const int Plays = 10;

    /// <summary>What the usage ledger calls this program.</summary>
    private const string HostName = "evals";

    private readonly EvalReport _report = new(screen);

    /// <summary>Plays the conversation, keeps the run in its file after every play, and gives it back.</summary>
    public async Task<EvalRunRecord> RunAsync(EvalConversation conversation)
    {
        var run = new EvalRunRecord(conversation.Name, Plays, TimeProvider.System.GetUtcNow());
        // Written before anything is asked: a folder that can't be written to is found while nothing is spent.
        var file = new EvalRunFile(bench.Folder, run);
        file.Write(run);

        using var spent = UsageScope.Begin(host: HostName);
        while (run.Stopped is null && run.Plays.Count < Plays)
        {
            run = await PlayOnceAsync(run, conversation, spent);
            file.Write(run);
        }

        _report.TellEnd(run, spent.Records, file);
        return run;
    }

    /// <summary>The run with one more play in it, or with why there is none.</summary>
    private async Task<EvalRunRecord> PlayOnceAsync(EvalRunRecord run, EvalConversation conversation, UsageScope spent)
    {
        var limit = new SpendingLimit(spent);
        try
        {
            IReadOnlyList<PlayedTurn> played = [];
            await using (var eye = await PretendEye.StartAsync())
                await bench.RunAsync(eye, async (engine, context, stopping) =>
                {
                    run = run with
                    {
                        Model = context.Llm.Model,
                        ShownIn = context.Display
                    };
                    if (run.Plays.Count == 0) _report.TellStart(run, context.Llm.Model);

                    using var _ = UsageScope.Begin(session: $"play-{run.Plays.Count + 1}", check: limit);
                    played = await new EvalPlayer(engine, eye).PlayAsync(conversation, stopping);
                });

            run = run with { Plays = [.. run.Plays, EvalPlay.Of(conversation, played)] };
            _report.TellLastPlay(run);
        }
        // Whatever broke the play, it says nothing about how well the model does the job, and what was measured and
        // paid for before it still counts.
        catch (Exception broken)
        {
            run = run with { Stopped = StopReason.Of(broken, run, limit) };
        }

        return spent.Records.Count == 0 ? run : run with { Usage = spent.Total() };
    }
}
