using System.Globalization;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Core.Pricing.Rates;
using LouisAgent.Core.Usage.Budgets;
using LouisAgent.Core.Usage.Records;
using Nagwag.Bench.Checks.Messages;
using Nagwag.Bench.Checks.Messages.Holes;

namespace Nagwag.Bench.Checks.Evals.Stops;

/// <summary>
/// The most one run may spend. The framework asks it before every request to the model, so a run goes past it by one
/// request at most.
/// </summary>
/// <param name="run">
/// The whole run's scope, which hears what every request that was answered cost, whichever conversation it was for.
/// </param>
/// <param name="mostUsd">
/// The limit, in the US dollars the model is paid in, so it holds on a day with no exchange rate too.
/// </param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0007-measure-every-request.md">the framework's ADR 0007: measure every request</seealso>
public sealed class SpendingLimit(UsageScope run, decimal mostUsd) : IBudgetCheck
{
    /// <summary>What the framework calls this limit.</summary>
    private const string Id = "evals-run";

    /// <summary>How many requests it let through.</summary>
    private int _asked;

    /// <summary>
    /// Whether it knows what every request so far cost. Once it doesn't it can't hold, so it stops the run.
    /// </summary>
    public bool KnowsTheCost => run.Total().Unpriced == 0;

    /// <summary>
    /// How many requests failed after they were asked. The framework keeps no record of those, so what they cost is in
    /// no total.
    /// </summary>
    public int Failed => _asked - run.Total().Requests;

    /// <inheritdoc />
    public ValueTask<BudgetVerdict> BeforeAsync(UsageScope scope, CancellationToken cancellationToken)
    {
        // The last gate before a request is paid for, so a stop that came at any moment is heeded here.
        cancellationToken.ThrowIfCancellationRequested();

        var spent = run.Total().Cost ?? 0;
        if (KnowsTheCost && spent < mostUsd)
        {
            _asked++;
            return ValueTask.FromResult(BudgetVerdict.Go);
        }

        var reached = new BudgetReached(Id, spent, mostUsd, null);
        return ValueTask.FromResult(new BudgetVerdict(reached, []));
    }

    /// <summary>An amount in US dollars, as a person reads it on any machine.</summary>
    public static string InDollars(decimal usd) => string.Create(CultureInfo.InvariantCulture, $"${usd}");

    /// <summary>The limit as a person reads it: in dollars, and about how much that is in the currency shown.</summary>
    public string Describe(DisplayCurrency? shownIn)
    {
        var dollars = InDollars(mostUsd);
        if (shownIn is not { Converts: true }) return dollars;

        var converted = string.Create(CultureInfo.InvariantCulture, $"{shownIn.Symbol}{mostUsd * shownIn.Rate:0.00}");
        var inBoth = new LimitInBothHoles(dollars, converted);
        return MessageText.Format(ChecksUserText.LimitInBoth, inBoth);
    }
}
