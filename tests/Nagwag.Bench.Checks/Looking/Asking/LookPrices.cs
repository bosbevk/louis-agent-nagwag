using LouisAgent.Core.Pricing.Prices;
using Microsoft.Extensions.AI;

namespace Nagwag.Bench.Checks.Looking.Asking;

/// <summary>
/// The prices of the trial's models, and the most one call can cost at them, worked out before it is made.
/// </summary>
/// <param name="table">The prices, per million tokens in US dollars.</param>
public sealed class LookPrices(PriceTable table)
{
    /// <summary>How many pixels make a token of a picture.</summary>
    private const int PixelsPerToken = 750;

    /// <summary>Letters to a token, taken low so the words are never counted short.</summary>
    private const int LettersPerToken = 2;

    /// <summary>What a request carries beside its words and pictures, taken high.</summary>
    private const int Overhead = 1_000;

    private const decimal PerPrice = 1_000_000m;

    /// <summary>The trial's own price file, which lies beside the program.</summary>
    public static LookPrices Load() =>
        new(PriceTable.Load(Path.Combine(AppContext.BaseDirectory, LookSettings.PricesFile)));

    /// <summary>The table itself, which the usage ledger prices an answer by.</summary>
    public PriceTable Table => table;

    /// <summary>Whether this model has a price.</summary>
    public bool Knows(string model) => table.Find(model) is not null;

    /// <summary>
    /// The most this call can cost: all it sends at the dearest price of sending, and the longest answer, its thinking
    /// included.
    /// </summary>
    public decimal Most(PlannedCall call)
    {
        var price = table.Find(call.Model)!;
        var request = LookRequest.Build(call);
        var letters = request.Messages.SelectMany(message => message.Contents).OfType<TextContent>()
            .Sum(text => text.Text.Length) + (LookAnswer.Format.Schema?.GetRawText().Length ?? 0);
        long tokens = Overhead + (letters / LettersPerToken) +
            call.Photos.Sum(photo => ((long)photo.Width * photo.Height / PixelsPerToken) + 1);

        TokenPrices tier = price.LongPrompt is { } longer && tokens > longer.AboveTokens ? longer : price;
        var sent = Math.Max(tier.Input, Math.Max(tier.CacheWrite5m, tier.CacheWrite1h));
        return ((tokens * sent) + (LookSettings.MostAnswerTokens * tier.Output)) / PerPrice;
    }
}
