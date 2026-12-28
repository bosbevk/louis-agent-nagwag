using LouisAgent.Core.Usage.Budgets;
using LouisAgent.Core.Usage.Records;

namespace Nagwag.Bench.Cli.Awake;

/// <summary>
/// The most one turn of the AI that is woken may cost, the reading of its photo too. The framework asks before each
/// request, so a turn goes past it by one request at most. With a request whose cost nobody knows it can't hold, so
/// then it lets no other go.
/// </summary>
/// <remarks>
/// One at most holds since a turn's requests never overlap: the framework runs the calls of one reply at once only for
/// toolsets that say they are safe for that, and the woken AI's don't.
/// </remarks>
/// <param name="mostUsd">The limit, in the US dollars the model is paid in.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0007-measure-every-request.md">the framework's ADR 0007: measure every request</seealso>
internal sealed class TurnBudget(decimal mostUsd) : IBudgetCheck
{
    /// <summary>What the framework calls this limit.</summary>
    private const string Id = "awake-turn";

    /// <summary>The turn's scope, which hears what each of its requests cost.</summary>
    public UsageScope? Turn { get; set; }

    /// <inheritdoc />
    public ValueTask<BudgetVerdict> BeforeAsync(UsageScope scope, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var spent = (Turn ?? scope).Total();
        if (spent.Unpriced == 0 && (spent.Cost ?? 0) < mostUsd) return ValueTask.FromResult(BudgetVerdict.Go);

        var reached = new BudgetReached(Id, spent.Cost ?? 0, mostUsd, null);
        return ValueTask.FromResult(new BudgetVerdict(reached, []));
    }
}
