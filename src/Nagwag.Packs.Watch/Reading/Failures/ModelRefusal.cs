namespace Nagwag.Packs.Watch.Reading.Failures;

/// <summary>
/// Why a model's provider turned a request down, as far as anything here acts on it. Each provider says it in its own
/// way, so the program that knows the provider tells which it was.
/// </summary>
public enum ModelRefusal
{
    /// <summary>Any other failure, which nothing here tells apart.</summary>
    Other,

    /// <summary>It doesn't take a request made this way.</summary>
    BadRequest,

    /// <summary>What it was sent is longer than the model can take in.</summary>
    TooLong,

    /// <summary>The balance is used up, or a spending limit is reached, so it takes no request for now.</summary>
    CreditUsedUp,

    /// <summary>
    /// A spending limit of the program it runs in, as an eval's, stopped the request before the provider saw it.
    /// </summary>
    BudgetReached,

    /// <summary>
    /// Nobody turned anything down: a turn ran out of its own time, or the AI never said how it ended.
    /// </summary>
    NotRefused
}
