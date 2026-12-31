using System.Globalization;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Core.Pricing.Prices;
using LouisAgent.Core.Pricing.Rates;
using LouisAgent.Core.Usage.Records;
using LouisAgent.Core.Usage.Sinks;
using Nagwag.Bench.Cli.Messages.Bar;
using Nagwag.Bench.Cli.Messages.Bar.Holes;

namespace Nagwag.Bench.Cli.Bar;

/// <summary>
/// What every agent of this program spent since the chat opened, added up from the records the ledger writes. It only
/// tells, and holds nobody back.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0007-measure-every-request.md">the framework's ADR 0007: measure every request</seealso>
internal sealed class SessionSpending
{
    /// <summary>From this amount on, cents say enough.</summary>
    private const decimal CentsAreEnough = 0.10m;

    /// <summary>The digits after the comma of an amount too small for cents.</summary>
    private const int SmallDigits = 4;

    private static readonly NumberFormatInfo Comma = new() { NumberDecimalSeparator = "," };

    private readonly Lock _gate = new();
    private readonly PriceTable _prices;
    private readonly DisplayCurrency _shownIn;
    private readonly bool _isCounted;
    private decimal _spent;
    private bool _hasUnknown;

    /// <summary>Begins at nothing, with somebody counting or not.</summary>
    private SessionSpending(PriceTable prices, DisplayCurrency shownIn, bool isCounted) =>
        (_prices, _shownIn, _isCounted) = (prices, shownIn, isCounted);

    /// <summary>Counts what this ledger writes from now on.</summary>
    /// <param name="ledger">The program's own; none where the settings switch it off.</param>
    /// <param name="prices">What the ledger prices with.</param>
    /// <param name="shownIn">The currency the chat shows costs in.</param>
    public static SessionSpending Of(SpendTally? ledger, PriceTable prices, DisplayCurrency shownIn)
    {
        var written = (ledger?.Inner as PricingUsageSink)?.Inner as JsonlUsageSink;
        var spending = new SessionSpending(prices, shownIn, written is not null);
        if (written is not null) written.UsageRecorded += spending.Add;
        return spending;
    }

    /// <summary>The amount so far in words, which says so when it is only the least it can be.</summary>
    public string Describe()
    {
        if (!_isCounted) return MessageText.Format(BarUserText.NotCounted);

        var (spent, hasUnknown) = Read();
        var amount = new AmountHoles(WriteAmount(spent * _shownIn.Rate));
        return MessageText.Format(hasUnknown ? BarUserText.SpentAtLeast : BarUserText.Spent, amount);
    }

    /// <summary>Adds one request. It is called on the way of a model's answer, so it only adds.</summary>
    private void Add(UsageRecord record)
    {
        // Its parent's row says the same amount again.
        if (record.IsRolledUpByItsParent) return;

        lock (_gate)
        {
            _spent += record.Cost?.Amount ?? 0;
            _hasUnknown |= record.Cost is null && !IsFree(record.Model);
        }
    }

    /// <summary>
    /// Whether this model costs nothing whatever it is asked, so a request that was stopped cost nothing either.
    /// </summary>
    private bool IsFree(string? model) =>
        _prices.Find(model) is { Input: 0, Output: 0, CacheRead: 0, CacheWrite5m: 0, CacheWrite1h: 0 };

    /// <summary>Both as they stand at one moment.</summary>
    private (decimal Spent, bool HasUnknown) Read()
    {
        lock (_gate) return (_spent, _hasUnknown);
    }

    /// <summary>
    /// An amount with its currency as the chat writes that, and a comma: cents, or a small one's first digits.
    /// </summary>
    private string WriteAmount(decimal amount)
    {
        var number = amount switch
        {
            0 => "0",
            < CentsAreEnough => RoundUp(amount).ToString("0.00##", Comma),
            _ => amount.ToString("0.00", Comma)
        };
        return _shownIn.Symbol == _shownIn.Code ? $"{number} {_shownIn.Code}" : $"{_shownIn.Symbol}{number}";
    }

    /// <summary>Rounds a small amount up, so what cost something never reads as nothing.</summary>
    private static decimal RoundUp(decimal amount) =>
        decimal.Round(amount, SmallDigits, MidpointRounding.ToPositiveInfinity);
}
