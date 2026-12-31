using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using LouisAgent.Core.Usage.Records;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Evals.Stops;
using Nagwag.Bench.Checks.Messages.Holes.Scenes;
using Nagwag.Bench.Checks.Messages.Scenes;
using Nagwag.Bench.Checks.Scenes.Asking;
using Nagwag.Bench.Checks.Scenes.Counting;
using Nagwag.Bench.Checks.Scenes.Kept;
using Nagwag.Bench.Checks.Scenes.Stops;
using Nagwag.Bench.Checks.Scenes.Telling;
using Nagwag.Bench.Checks.Scenes.Written;
using Nagwag.Packs.Watch.Movements.Waking.Turns;

namespace Nagwag.Bench.Checks.Scenes;

/// <summary>
/// Asks the model about each written scene in each form, and counts what is wrong with its answers. Each answer is kept
/// as it comes, and a second start asks only what has no answer yet.
/// </summary>
/// <param name="model">Asks the model, and must not ask again by itself when a request fails.</param>
/// <param name="asked">Which model it is.</param>
/// <param name="plan">What it is asked, and what that may use.</param>
/// <param name="price">What it costs.</param>
/// <param name="kept">Where the trial is kept.</param>
/// <param name="screen">Where the person reads how it goes.</param>
public sealed class SceneTrial(IChatClient model, SceneModel asked, TrialPlan plan, TrialPrice price, TrialFile kept,
    TextWriter screen)
{
    /// <summary>Asks what is still open, and says whether every question has its answer.</summary>
    /// <param name="stopping">The person's stop.</param>
    public async Task<EvalVerdict> RunAsync(CancellationToken stopping = default)
    {
        using var spent = UsageScope.Begin(host: EvalsSettings.Name);
        var limit = new SpendingLimit(spent, plan.MostUsd);
        using var held = UsageScope.Begin(session: nameof(SceneTrial), check: limit);
        var answered = kept.Answers;
        var open = plan.Asks.Where(ask => !answered.ContainsKey(ask.Key)).ToList();
        var starts = new TrialStartsHoles(asked.Name, open.Count, answered.Count, plan.MostRequests, plan.MostUsd);
        await screen.WriteLineAsync(MessageText.Format(SceneTrialText.Starts, starts));

        string? whyNot = null;
        foreach (var ask in open)
        {
            whyNot = await AskAsync(ask, spent, TellBroken, stopping);
            if (whyNot is not null) break;
        }

        await screen.WriteLineAsync(TrialReport.Tell(plan, kept.Answers));
        if (whyNot is null) return EvalVerdict.Passed;

        await screen.WriteLineAsync(whyNot);
        return EvalVerdict.Unfinished;

        string TellBroken(Exception broken) => StopReason.Of(broken, asked.Name, null, limit, stopping);
    }

    /// <summary>One question, kept before it is sent and again with its answer. It gives why the trial stops.</summary>
    private async Task<string?> AskAsync(SceneAsk ask, UsageScope spent, Func<Exception, string> tellBroken,
        CancellationToken stopping)
    {
        var messages = SceneRequest.Write(ask);
        PictureGuard.Check(messages);
        var most = price.MostOf(messages);
        if (TrialStops.FindWhyNot(plan, kept, most) is { } whyNot) return whyNot;
        if (stopping.IsCancellationRequested) return tellBroken(new OperationCanceledException(stopping));

        kept.Add(new TrialLine(ask.Key, most, Answer: null));
        try
        {
            var before = spent.Records.Count;
            var began = Stopwatch.GetTimestamp();
            var response = await model.GetResponseAsync(messages, SceneRequest.OptionsWith(plan.Effort ?? asked.Effort),
                stopping);
            var answer = Read(ask, response, Stopwatch.GetElapsedTime(began), most,
                spent.Records.Skip(before).LastOrDefault());
            kept.Add(new TrialLine(ask.Key, most, answer));
            await screen.WriteLineAsync(MessageText.Format(SceneTrialText.Answered,
                new TrialAnsweredHoles(ask.Key, $"{answer.Ending?.ToString() ?? "-"}", answer.Words)));
            return null;
        }
        // Whatever broke it once would break the next one too, and each try is a request.
        catch (Exception broken)
        {
            return tellBroken(broken);
        }
    }

    /// <summary>
    /// What came of it. The ledger's record knows what was kept for the next request and so the real cost. Without one
    /// it is the most those tokens can cost.
    /// </summary>
    private TrialAnswer Read(SceneAsk ask, ChatResponse response, TimeSpan took, decimal most, UsageRecord? record)
    {
        var call = response.Messages.SelectMany(message => message.Contents).OfType<FunctionCallContent>()
            .FirstOrDefault(one => one.Name == nameof(EndingTools.Conclude));
        var (finding, words) = call is null
            ? PrintedConclude.Read(response.Text)
            : (ReadArgument(call, "finding"), ReadArgument(call, "answer"));
        Finding? ending = Enum.TryParse<Finding>(finding, out var found) ? found : null;
        // It may also call the tool without words and write them beside the call.
        var isBeside = call is not null && words.Length == 0 && ending is not Finding.NothingNew;
        if (isBeside) words = response.Text.Trim();
        var (sent, wrote) = record?.Tokens is { } used
            ? (used.Input + (used.CacheRead ?? 0) + (used.CacheWrite ?? 0), used.Output)
            : (response.Usage?.InputTokenCount, response.Usage?.OutputTokenCount);
        var atMost = sent is { } tokensIn && wrote is { } tokensOut ? price.Of(tokensIn, tokensOut) : most;
        return new TrialAnswer(ending, words, WrittenScenes.Of(ask).MayEndWith(ending), AnswerCounter.Count(ask, words),
            sent, wrote, Math.Round(took.TotalSeconds, 1), record?.Cost?.Amount ?? atMost,
            (call is null || isBeside) && response.Text.Length > 0 ? response.Text : null);
    }

    private static string ReadArgument(FunctionCallContent? call, string name) =>
        call?.Arguments?.TryGetValue(name, out var value) is true ? $"{value}" : "";
}
