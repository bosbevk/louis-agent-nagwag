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
    /// How the providers name a balance that is used up or a spending limit that is reached. They send it with the
    /// status of a bad request or of too many requests, so the status alone doesn't tell it.
    /// </summary>
    private static readonly IReadOnlyList<string> NoMoneyWords =
    [
        // Claude's: the balance, the limits a person sets for the account or a workspace, and the account's own cap.
        "credit balance is too low",
        "reached your specified API usage limits",
        "reached your specified workspace API usage limits",
        "enforced_spend_limit_reached",
        // OpenAI's: the balance, and the limits of an organization, a project or a key.
        "insufficient_quota",
        "credit_balance_exhausted",
        "spend_limit_exceeded",
        "organization_usage_limit_exceeded"
    ];

    /// <summary>How llama's server, Claude and OpenAI say that a request is longer than the model takes.</summary>
    private static readonly IReadOnlyList<string> TooLongWords =
    [
        "exceed_context_size_error",
        "exceeds the available context size",
        "prompt is too long",
        "context_length_exceeded"
    ];

    /// <summary>
    /// What this failure was. An account limit the framework named counts as credit used up. Ollama's client drops the
    /// words of a refusal for too many requests, so its cloud's used-up plan isn't told from a busy minute.
    /// </summary>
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
        HttpStatusCode.BadRequest or HttpStatusCode.TooManyRequests when Names(NoMoneyWords, words) =>
            ModelRefusal.CreditUsedUp,
        HttpStatusCode.BadRequest when Names(TooLongWords, words) => ModelRefusal.TooLong,
        HttpStatusCode.BadRequest => ModelRefusal.BadRequest,
        _ => ModelRefusal.Other
    };

    /// <summary>Whether a provider's error says one of these.</summary>
    private static bool Names(IReadOnlyList<string> reasons, string words) =>
        reasons.Any(one => words.Contains(one, StringComparison.OrdinalIgnoreCase));
}
