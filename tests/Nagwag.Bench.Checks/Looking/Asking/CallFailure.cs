using System.Net;
using Anthropic.Exceptions;

namespace Nagwag.Bench.Checks.Looking.Asking;

/// <summary>
/// What is known of a call that failed: its kind and status, and whether the credit is used up. The other side's words
/// are never kept, since they can repeat the key.
/// </summary>
/// <param name="Kind">The kind of failure, as a person reads it.</param>
/// <param name="IsCreditUsedUp">Whether the model's side refused it for want of credit.</param>
public sealed record CallFailure(string Kind, bool IsCreditUsedUp)
{
    /// <summary>What the model's side says when there is no credit left.</summary>
    private const string CreditWords = "credit balance is too low";

    /// <summary>What this failure is.</summary>
    public static CallFailure Of(Exception broken)
    {
        for (var one = broken; one is not null; one = one.InnerException)
        {
            HttpStatusCode? status = one switch
            {
                AnthropicApiException refused => refused.StatusCode,
                HttpRequestException failed => failed.StatusCode,
                _ => null
            };
            if (status is not { } code) continue;

            var used = code is HttpStatusCode.BadRequest or HttpStatusCode.PaymentRequired &&
                one.Message.Contains(CreditWords, StringComparison.OrdinalIgnoreCase);
            return new CallFailure($"{one.GetType().Name} {(int)code}", used);
        }

        return new CallFailure(broken.GetType().Name, false);
    }
}
