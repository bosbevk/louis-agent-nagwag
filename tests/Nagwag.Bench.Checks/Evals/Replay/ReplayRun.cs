using LouisAgent.Abstractions.Messages;
using LouisAgent.Core.Llm.Providers;
using LouisAgent.Core.Usage.Records;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Evals.Records.Plays;
using Nagwag.Bench.Checks.Evals.Stops;
using Nagwag.Bench.Checks.Messages;
using Nagwag.Bench.Testing.Evals;
using Nagwag.Bench.Testing.Eye;

namespace Nagwag.Bench.Checks.Evals.Replay;

/// <summary>
/// Plays a kept run's conversation back to the agent as it is now, and marks what was answered then by today's facts.
/// No model is asked and no tool is run, so it costs nothing, and says nothing of what a model would answer today.
/// </summary>
/// <param name="screen">Where the person reads how it goes.</param>
/// <param name="standIn">
/// One more provider, which the settings may name to have a test play the model. A real replay gives none.
/// </param>
public sealed class ReplayRun(TextWriter screen, ILlmProvider? standIn = null)
{
    private readonly LiveBench _bench = new(standIn) { WithoutKey = true };
    private readonly EvalReport _report = new(screen);

    /// <summary>
    /// Plays these back, one after another, and gives back what they came to, which is kept in no file. It ends at the
    /// first that the recording no longer fits.
    /// </summary>
    public async Task<EvalRunRecord> RunAsync(RecordedPlays recorded, CancellationToken stopping = default)
    {
        var conversation = recorded.Conversation;
        var planned = new ConversationRecord(conversation.Id, recorded.Plays.Count);
        var replay = new EvalRunRecord(conversation.Id, [planned], TimeProvider.System.GetUtcNow());
        _report.TellReplay(recorded);

        // What comes from a recording costs nothing, so this limit is only for a request that shouldn't be there.
        using var spent = UsageScope.Begin(host: EvalsSettings.Name);
        var limit = new SpendingLimit(spent, EvalRun.MostUsdForOne);
        try
        {
            stopping.ThrowIfCancellationRequested();
            // The agent reads its tools from an Eye, but gives it no order, so one Eye does for every play.
            await using var eye = await PretendEye.StartAsync(conversation.Scene);
            await _bench.RunAsync(eye, async (player, _, ending) =>
            {
                while (replay.Stopped is null && replay.Measured < recorded.Plays.Count)
                    replay = await PlayBackAsync(recorded, replay, player, limit, ending);
            }, stopping: stopping);
        }
        catch (Exception broken)
        {
            replay = replay.Stop(StopReason.Of(broken, recorded.Run.Model, null, limit, stopping));
        }

        _report.TellOutcomes(replay);
        return replay;
    }

    /// <summary>The replay with its next play in it, or with why that one can't be marked.</summary>
    private async Task<EvalRunRecord> PlayBackAsync(RecordedPlays recorded, EvalRunRecord replay, EvalPlayer player,
        SpendingLimit limit, CancellationToken ending)
    {
        // The framework needn't ask the limit for an answer it has, so a stop is heard here too.
        ending.ThrowIfCancellationRequested();
        var conversation = recorded.Conversation;
        var number = replay.Measured + 1;
        using var _ = UsageScope.Begin(session: $"{conversation.Id}-{number}", check: limit);
        using var recording = Recordings.PlayBack(recorded.Run, conversation.Id, number);
        var again = await player.PlayAsync(conversation, ending);

        // The Eye did nothing now, so what it did is in the run's file alone, and that has to be of this very chat.
        List<PlayedTurn> then = [.. recorded.Plays[number - 1].Turns.Select(turn => turn.Played)];
        if (then.Count != again.Count || !then.Zip(again).All(turn => turn.First.WentAs(turn.Second)))
            return replay.Stop(MessageText.Format(ChecksUserText.WentAnotherWay));

        var marked = replay.With(conversation.Id, EvalPlay.Of(conversation, then));
        _report.TellLastPlay(marked.Find(conversation.Id));
        return marked;
    }
}
