using LouisAgent.Core.Usage.Budgets;
using LouisAgent.Core.Usage.Records;

namespace Nagwag.Bench.Cli.Awake;

/// <summary>
/// The most one turn of the AI that is woken may cost, the reading of its photo and the first word about it too. The
/// framework asks before each request, so a turn goes past it by one request of the AI's at most, and by the first
/// word that runs beside it. With a request of the AI's whose cost nobody knows it can't hold, so then it lets no other
/// go. A first word of unknown cost holds none back, since it may never cost the person the AI's own.
/// </summary>
/// <remarks>
/// One at most holds since the AI's requests never overlap: the framework runs the calls of one reply at once only for
/// toolsets that say they are safe for that, and the woken AI's don't.
/// </remarks>
/// <param name="mostUsd">The limit, in the US dollars the model is paid in.</param>
/// <param name="whole">The scope of the whole turn, the first word's too; none when there is only the AI's.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0007-measure-every-request.md">the framework's ADR 0007: measure every request</seealso>
internal sealed class TurnBudget(decimal mostUsd, UsageScope? whole) : IBudgetCheck
{
    /// <summary>What the framework calls this limit.</summary>
    private const string Id = "awake-turn";

    /// <summary>The scope of the AI's own requests, which hears what each of them cost.</summary>
    public UsageScope? Turn { get; set; }

    /// <inheritdoc />
    public ValueTask<BudgetVerdict> BeforeAsync(UsageScope scope, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var own = (Turn ?? scope).Total();
        var spent = (whole?.Total() ?? own).Cost ?? 0;
        if (own.Unpriced == 0 && spent < mostUsd) return ValueTask.FromResult(BudgetVerdict.Go);

        var reached = new BudgetReached(Id, spent, mostUsd, null);
        return ValueTask.FromResult(new BudgetVerdict(reached, []));
    }
}
