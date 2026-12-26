using LouisAgent.Core.Usage.Records;
using LouisAgent.Core.Usage.Reports;
using LouisAgent.Evals.Grading;
using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Checks.Evals.Stops;

namespace Nagwag.Bench.Checks.Judging.Marks;

/// <summary>
/// Has the judge mark one criterion after another, all of them under one spending limit, and says why it stopped when
/// it did.
/// </summary>
public sealed class Marking : IDisposable
{
    private readonly LiveJudge _judge;
    private readonly UsageScope _spent;
    private readonly SpendingLimit _limit;

    /// <summary>The marking by this judge, which may spend this much, in US dollars.</summary>
    public Marking(LiveJudge judge, decimal mostUsd)
    {
        _judge = judge;
        _spent = UsageScope.Begin(host: EvalsSettings.Name);
        _limit = new SpendingLimit(_spent, mostUsd);
    }

    /// <summary>Why nothing more is asked; none while more may be.</summary>
    public string? Stopped { get; private set; }

    /// <summary>What it may spend, as a person reads it.</summary>
    public string Limit => _limit.Describe(_judge.ShownIn);

    /// <summary>Every request that was answered, also when the answer was no mark.</summary>
    public IReadOnlyList<UsageRecord> Requests => _spent.Records;

    /// <summary>The tokens and the cost of them all.</summary>
    public UsageTotal Usage => _spent.Total();

    /// <summary>How many requests failed after they were asked, so what they cost isn't known.</summary>
    public int FailedRequests => _limit.Failed;

    /// <summary>
    /// The mark for this criterion. None when the judge gave no answer that can be one, which is never "not met", or
    /// when the marking stopped.
    /// </summary>
    public async Task<JudgedMark?> MarkAsync(CriterionAsk ask, CancellationToken stopping = default)
    {
        if (Stopped is not null) return null;

        try
        {
            // The run's scope is current only where the marking was made. Asked from anywhere else, a request
            // would cost nothing as far as the limit can see.
            using var counted = _spent.Activate();
            stopping.ThrowIfCancellationRequested();
            using var _ = UsageScope.Begin(session: ask.Name, check: _limit);
            return await _judge.MarkAsync(ask, stopping);
        }
        // The model answered, and it was no mark. That is the judge's trouble and not the agent's.
        catch (JudgeFailedException unfit) when (unfit.InnerException is null)
        {
            return null;
        }
        // Whatever else broke would break the next one too.
        catch (Exception broken)
        {
            Stopped = StopReason.Of(broken, LiveJudge.Model, _judge.ShownIn, _limit, stopping);
            return null;
        }
    }

    /// <summary>Counts no more.</summary>
    public void Dispose() => _spent.Dispose();
}
