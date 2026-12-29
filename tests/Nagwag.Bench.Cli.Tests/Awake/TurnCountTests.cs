using LouisAgent.Core.Usage.Budgets;
using LouisAgent.Core.Usage.Records;
using Nagwag.Bench.Cli.Awake;
using Nagwag.Packs.Watch.Movements.Waking;

namespace Nagwag.Bench.Cli.Tests.Awake;

/// <summary>
/// What a turn costs that the program begins with a look of its own. The day's limit goes by it, so nothing that was
/// paid for may be left out.
/// </summary>
public sealed class TurnCountTests
{
    /// <summary>The look and the AI's own turn inside it are one cost.</summary>
    [Test]
    public async Task TheLookAndTheAisTurn_AreOneCost()
    {
        var agent = NewAgent();
        await agent.CountAsync(() =>
        {
            Spend(0.001m);
            using var own = UsageScope.Begin(host: "awake", session: "test", turn: 1);
            Spend(0.004m);
            return Task.CompletedTask;
        });

        Assert.That(agent.LastTurnCost, Is.EqualTo(0.005m));
    }

    /// <summary>One request of unknown cost makes the turn's unknown, also when the turn fails.</summary>
    [Test]
    public void AnUnknownCost_IsNeverZero()
    {
        var agent = NewAgent();

        Assert.ThrowsAsync<InvalidOperationException>(() => agent.CountAsync(() =>
        {
            Spend(null);
            throw new InvalidOperationException();
        }));
        Assert.That(agent.LastTurnCost, Is.Null);
    }

    /// <summary>A look that used up the turn's limit, or more than that, leaves nothing for the AI.</summary>
    [TestCase(0.02)]
    [TestCase(0.05)]
    public async Task ALookThatUsedUpTheLimit_LeavesNothing(decimal look)
    {
        var budget = AwakeAgent.BudgetAfter(0.02m, look);
        using var own = UsageScope.Begin(host: "awake", session: "test", turn: 1, check: budget);
        budget.Turn = own;

        Assert.That(await budget.BeforeAsync(own, CancellationToken.None), Is.Not.EqualTo(BudgetVerdict.Go));
    }

    /// <summary>A look that cost less leaves the rest.</summary>
    [Test]
    public async Task ACheapLook_LeavesTheRest()
    {
        var budget = AwakeAgent.BudgetAfter(0.02m, 0.004m);
        using var own = UsageScope.Begin(host: "awake", session: "test", turn: 1, check: budget);
        budget.Turn = own;
        var first = await budget.BeforeAsync(own, CancellationToken.None);
        Spend(0.017m);

        Assert.That(first, Is.EqualTo(BudgetVerdict.Go));
        Assert.That(await budget.BeforeAsync(own, CancellationToken.None), Is.Not.EqualTo(BudgetVerdict.Go));
    }

    /// <summary>One whose engine is never asked for, since the turns here are the test's own.</summary>
    private static AwakeAgent NewAgent() => new(() => throw new InvalidOperationException(), [], WakeLimits.Default);

    /// <summary>Has a request counted where the framework counts one, as the turn runs.</summary>
    private static void Spend(decimal? dollars)
    {
        var turn = UsageScope.Current!;
        var asked = new UsageRecord(DateTimeOffset.UnixEpoch, Round: 1, UsagePurpose.Turn, turn.Host, turn.Session,
            turn.Turn, Task: null, Run: null, Service: null, Model: null, new UsageTokens(null, null, null, null, null),
            DurationMs: 0, Stop: null);
        turn.Add(dollars is { } known ? asked with { Cost = new UsageCost("USD", known, null) } : asked);
    }
}
