using System.Diagnostics;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Core.Usage.Records;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Evals.Stops;
using Nagwag.Bench.Checks.Looking.Asking;
using Nagwag.Bench.Checks.Looking.Cases;
using Nagwag.Bench.Checks.Looking.Marking;
using Nagwag.Bench.Checks.Looking.Results;
using Nagwag.Bench.Checks.Messages.Holes.Looking;
using Nagwag.Bench.Checks.Messages.Holes.Looking.Runs;
using Nagwag.Bench.Checks.Messages.Holes.Looking.Table;
using Nagwag.Bench.Checks.Messages.Looking;

namespace Nagwag.Bench.Checks.Looking;

/// <summary>Makes every call of the trial, one at a time, and keeps each as it comes.</summary>
/// <param name="looker">The models.</param>
/// <param name="screen">Where the person reads.</param>
/// <param name="mostUsd">The most the run may spend; a test sets it lower, nothing sets it higher.</param>
public sealed class LookRun(LiveLooker looker, TextWriter screen, decimal mostUsd = LookSettings.MostUsd)
{
    private readonly List<LookResult> _calls = [];

    /// <summary>What the answered calls cost, and what the failed ones could have.</summary>
    private decimal _spent, _failed;

    private int _inARow;

    /// <summary>Runs the trial on the cases of this folder.</summary>
    public async Task<EvalVerdict> RunAsync(IReadOnlyList<LookCase> cases, string folder,
        CancellationToken stopping = default)
    {
        var path = Path.GetFullPath(Path.Combine(folder, LookResults.Name));
        if (File.Exists(path)) return Refuse(LookUserText.AlreadyKept, new LookFileHoles(path));
        var calls = PlannedCall.All(cases, LookSettings.Models, LookSettings.Times);
        if (calls.FirstOrDefault(call => !looker.Prices.Knows(call.Model)) is { } unpriced)
            return Refuse(LookUserText.NoPrice, new LookModelHoles(unpriced.Model));

        // Saved before anything is asked: a folder that can't be written to is found while nothing is spent.
        var stopped = Save(path, null);
        foreach (var call in calls)
        {
            if (stopped is not null) break;
            stopped = Save(path, await MakeAsync(call, stopping));
        }

        LookTable.Tell(_calls, screen);
        if (stopped is not null) screen.WriteLine(stopped);
        var spent = new LookSpentHoles(SpendingLimit.InDollars(_spent), SpendingLimit.InDollars(_failed), path);
        screen.WriteLine(MessageText.Format(LookUserText.Spent, spent));
        return stopped is null ? EvalVerdict.Passed : EvalVerdict.Unfinished;
    }

    /// <summary>Makes one call, unless it could pass the limit, and says why the run ends here when it does.</summary>
    private async Task<string?> MakeAsync(PlannedCall call, CancellationToken stopping)
    {
        if (stopping.IsCancellationRequested) return MessageText.Format(LookUserText.Stopped);

        var most = looker.Prices.Most(call);
        if (_spent + _failed + most > mostUsd)
        {
            var limit = new LookLimitHoles(SpendingLimit.InDollars(mostUsd));
            return MessageText.Format(LookUserText.LimitReached, limit);
        }

        using var counted = UsageScope.Begin(host: EvalsSettings.Name);
        var watch = new Stopwatch();
        try
        {
            watch.Start();
            var answer = await looker.AskAsync(call, stopping);
            watch.Stop();
            var cost = counted.Total();
            Keep(call, answer, watch.Elapsed.TotalSeconds, cost.Cost ?? 0);
            // A cost of none is an unknown one, never nothing, and the stop can't hold without it.
            if (cost.Cost is null || cost.Unpriced > 0) return MessageText.Format(LookUserText.CostUnknown);
            _spent += cost.Cost.Value;
            return TooManyFailures();
        }
        catch (Exception) when (stopping.IsCancellationRequested)
        {
            _failed += most;
            return MessageText.Format(LookUserText.Stopped);
        }
        catch (Exception broken)
        {
            var failure = CallFailure.Of(broken);
            _failed += most;
            _inARow++;
            _calls.Add(Result(call, Mark.Failed, watch.Elapsed.TotalSeconds, 0) with { Failure = failure.Kind });
            return failure.IsCreditUsedUp ? MessageText.Format(LookUserText.CreditUsedUp) : TooManyFailures();
        }
    }

    /// <summary>Marks an answer and keeps it; one that holds no form is a failed call, never a wrong one.</summary>
    private void Keep(PlannedCall call, ChatResponse answer, double seconds, decimal dollars)
    {
        var read = answer.FinishReason == ChatFinishReason.Length ? null : LookAnswer.Read(answer.Text);
        var mark = read is null ? new CallMark(Mark.Failed) : Marker.Of(call, read);
        _inARow = read is null ? _inARow + 1 : 0;
        _calls.Add(Result(call, mark.Mark, seconds, dollars) with
        {
            Answer = answer.Text,
            Failure = read is null ? answer.FinishReason?.Value ?? nameof(LookAnswer) : null,
            Found = mark.Found,
            Missing = mark.Missing,
            MadeUp = mark.MadeUp
        });
    }

    private static LookResult Result(PlannedCall call, Mark mark, double seconds, decimal dollars) =>
        new(call.Model, call.Case.Id, call.Case.Kind, call.HasStory, call.Time, call.Files, mark,
            Math.Round(seconds, 2), dollars);

    /// <summary>Why the run ends, after enough failed calls in a row.</summary>
    private string? TooManyFailures()
    {
        if (_inARow < LookSettings.FailuresThatEndIt) return null;

        var failures = new LookFailuresHoles(_inARow, _calls[^1].Failure ?? "");
        return MessageText.Format(LookUserText.FailedInARow, failures);
    }

    /// <summary>Puts the run on disk as it stands, and gives back why it ends, which may be that it couldn't.</summary>
    private string? Save(string path, string? stopped)
    {
        try
        {
            new LookResults(_calls, stopped).Save(path);
            return stopped;
        }
        catch (Exception refused) when (refused is IOException or UnauthorizedAccessException)
        {
            var why = new LookWhyHoles(refused.Message);
            return MessageText.Format(LookUserText.NotSaved, why);
        }
    }

    /// <summary>Says why nothing was asked.</summary>
    private EvalVerdict Refuse(LookUserText why, object holes)
    {
        screen.WriteLine(MessageText.Format(why, holes));
        return EvalVerdict.Unfinished;
    }
}
