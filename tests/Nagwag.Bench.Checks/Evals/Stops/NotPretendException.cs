using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Stops;

namespace Nagwag.Bench.Checks.Evals.Stops;

/// <summary>
/// What answers at the Eye's address doesn't say that every part of it is pretend, so it gets no order.
/// </summary>
public sealed class NotPretendException(Uri address) : Exception(Describe(address))
{
    /// <summary>What went wrong, naming where it was asked.</summary>
    private static string Describe(Uri address)
    {
        var asked = new NotPretendHoles(address);
        return MessageText.Format(ChecksUserText.NotPretend, asked);
    }
}
