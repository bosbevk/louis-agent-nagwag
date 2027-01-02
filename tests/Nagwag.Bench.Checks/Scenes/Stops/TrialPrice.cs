using System.Text;
using LouisAgent.Core.Pricing.Prices;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Checks.Scenes.Asking;

namespace Nagwag.Bench.Checks.Scenes.Stops;

/// <summary>
/// The most a request costs by the price table. The provider may keep the start of a request for the next one, and
/// writing it there is dearer than sending it, so every token counts at the dearer price.
/// </summary>
/// <param name="usdPerMillionIn">US dollars for a million tokens sent.</param>
/// <param name="usdPerMillionOut">US dollars for a million tokens written.</param>
public sealed class TrialPrice(decimal usdPerMillionIn, decimal usdPerMillionOut)
{
    private const decimal Million = 1_000_000m;

    /// <summary>Tokens a provider adds of its own for the tool, with room to spare.</summary>
    private const int TokensAdded = 2000;

    /// <summary>The prices of this model.</summary>
    public TrialPrice(TokenPrices prices) : this(Math.Max(prices.Input, prices.CacheWrite5m), prices.Output)
    {
    }

    /// <summary>What this many tokens cost at most, in US dollars.</summary>
    public decimal Of(long tokensIn, long tokensOut) =>
        (tokensIn * usdPerMillionIn + tokensOut * usdPerMillionOut) / Million;

    /// <summary>The most this request can cost. No token is shorter than one byte.</summary>
    public decimal MostOf(IReadOnlyList<ChatMessage> messages) =>
        Of(messages.Sum(message => Encoding.UTF8.GetByteCount(message.Text)) + TokensAdded, SceneRequest.MostTokensOut);
}
