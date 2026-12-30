using System.ClientModel;
using System.Net;
using Anthropic.Exceptions;
using LouisAgent.Core.Agent.Turns.Ending;
using LouisAgent.Core.Llm.Failures;
using LouisAgent.Core.Usage.Budgets;
using Nagwag.Packs.Watch.Reading.Failures;

namespace Nagwag.Bench.Cli.Thinking;

/// <summary>
/// Why a model's provider turned a request down, read from its error. The provider's own words are only looked at here,
/// and go no further.
/// </summary>
/// <remarks>Strategy (Gang of Four): the pack asks, and the program that knows the providers answers.</remarks>
internal static class ModelRefusals
{
    /// <summary>
    /// How Claude's provider words a balance that is used up, which it also sends as a bad request and not only as a
    /// payment that is required.
    /// </summary>
    private const string NoCreditWords = "credit balance is too low";

    /// <summary>What this failure was. An account limit the framework named counts as credit used up.</summary>
    public static ModelRefusal Of(Exception failure) => failure switch
    {
        AccountLimitException => ModelRefusal.CreditUsedUp,
        AnthropicApiException refused => Of(refused.StatusCode, $"{refused.Message} {refused.ResponseBody}"),
        ClientResultException { Status: > 0 } refused => Of((HttpStatusCode)refused.Status, refused.Message),
        HttpRequestException { StatusCode: { } status } refused => Of(status, refused.Message),
        BudgetReachedException => ModelRefusal.BudgetReached,
        OwedToolMissingException or OperationCanceledException => ModelRefusal.NotRefused,
        _ => ModelRefusal.Other
    };

    /// <summary>What an answer with this status and these words was.</summary>
    private static ModelRefusal Of(HttpStatusCode status, string words) => status switch
    {
        HttpStatusCode.PaymentRequired => ModelRefusal.CreditUsedUp,
        HttpStatusCode.BadRequest when words.Contains(NoCreditWords, StringComparison.OrdinalIgnoreCase) =>
            ModelRefusal.CreditUsedUp,
        HttpStatusCode.BadRequest => ModelRefusal.BadRequest,
        _ => ModelRefusal.Other
    };
}
