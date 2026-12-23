using System.Globalization;
using LouisAgent.Core.Pricing.Rates;
using LouisAgent.Core.Usage.Budgets;
using LouisAgent.Core.Usage.Records;

namespace Nagwag.Bench.Checks.Evals.Stops;

/// <summary>
/// The most one run may spend. The framework asks it before every request to the model, so a run goes past it by one
/// request at most.
/// </summary>
/// <param name="run">The whole run's scope, which hears what every request cost.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0007-measure-every-request.md">the framework's ADR 0007: measure every request</seealso>
public sealed class SpendingLimit(UsageScope run) : IBudgetCheck
{
    /// <summary>
    /// The limit, in the US dollars the model is paid in, so it holds on a day with no exchange rate too. It is more
    /// than twice what ten plays should cost.
    /// </summary>
    public const decimal MostUsd = 0.02m;

    /// <summary>What the framework calls this limit.</summary>
    private const string Id = "evals-run";

    /// <summary>
    /// Whether it knows what every request so far cost. Once it doesn't it can't hold, so it stops the run.
    /// </summary>
    public bool KnowsTheCost => run.Total().Unpriced == 0;

    /// <inheritdoc />
    public ValueTask<BudgetVerdict> BeforeAsync(UsageScope scope, CancellationToken cancellationToken)
    {
        var spent = run.Total().Cost ?? 0;
        if (KnowsTheCost && spent < MostUsd) return ValueTask.FromResult(BudgetVerdict.Go);

        var reached = new BudgetReached(Id, spent, MostUsd, null);
        return ValueTask.FromResult(new BudgetVerdict(reached, []));
    }

    /// <summary>The limit as a person reads it: in dollars, and about how much that is in the currency shown.</summary>
    public static string Describe(DisplayCurrency? shownIn)
    {
        var dollars = string.Create(CultureInfo.InvariantCulture, $"${MostUsd}");
        return shownIn is { Converts: true }
            ? string.Create(CultureInfo.InvariantCulture,
                $"{dollars}, about {shownIn.Symbol}{MostUsd * shownIn.Rate:0.00}")
            : dollars;
    }
}
