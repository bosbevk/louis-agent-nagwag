using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Evals.Stops;
using Nagwag.Bench.Checks.Looking.Asking;
using Nagwag.Bench.Checks.Looking.Cases;
using Nagwag.Bench.Checks.Messages.Holes.Looking.Runs;
using Nagwag.Bench.Checks.Messages.Looking;

namespace Nagwag.Bench.Checks.Looking;

/// <summary>Says how many calls a trial would make and the most they could cost, asking nothing.</summary>
public static class LookCount
{
    /// <summary>Tells it on this screen.</summary>
    public static void Tell(IReadOnlyList<LookCase> cases, LookPrices prices, TextWriter screen)
    {
        var calls = PlannedCall.All(cases, LookSettings.Models, LookSettings.Times);
        foreach (var model in calls.GroupBy(call => call.Model))
        {
            var one = new LookCountHoles(model.Key, model.Count(), Dollars(model.Sum(prices.Most)));
            screen.WriteLine(MessageText.Format(LookUserText.CountOfModel, one));
        }

        var all = new LookAllHoles(calls.Count, Dollars(calls.Sum(prices.Most)), Dollars(LookSettings.MostUsd));
        screen.WriteLine(MessageText.Format(LookUserText.CountOfAll, all));
    }

    /// <summary>An amount to the cent, rounded up, so it is never told short.</summary>
    private static string Dollars(decimal usd) =>
        SpendingLimit.InDollars(Math.Round(usd, 2, MidpointRounding.ToPositiveInfinity));
}
