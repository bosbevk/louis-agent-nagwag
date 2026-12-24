using System.Collections.Concurrent;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Bounds;

/// <summary>
/// Remembers which parts a bench run may not drive again, because a case couldn't leave them stopped and free.
/// </summary>
public sealed class SpentParts
{
    private readonly ConcurrentDictionary<BenchPart, FirstReason> _reasons = [];

    /// <summary>The parts spent in this run, for all of its cases.</summary>
    public static SpentParts ForTheRun { get; } = new();

    /// <summary>Spends a part for the rest of the run. If it was spent before, its first reason stands.</summary>
    public void Mark(BenchPart part, SpentReason reason, string caseId)
    {
        var first = new FirstReason(reason, caseId);
        _reasons.TryAdd(part, first);
    }

    /// <summary>Why this part was spent and by which case, or none while it may still be driven.</summary>
    public FirstReason? ReasonFor(BenchPart part) => _reasons.GetValueOrDefault(part);

    /// <summary>What first spent a part, and the case it happened in.</summary>
    public sealed record FirstReason(SpentReason Reason, string CaseId);
}
