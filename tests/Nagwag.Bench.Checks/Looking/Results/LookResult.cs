using Nagwag.Bench.Checks.Looking.Cases;
using Nagwag.Bench.Checks.Looking.Marking;

namespace Nagwag.Bench.Checks.Looking.Results;

/// <summary>One call as it was kept, its answer whole, so nobody has to pay again to look.</summary>
public sealed record LookResult(string Model, string Case, LookKind Kind, bool HasStory, int Time, string Files,
    Mark Mark, double Seconds, decimal Dollars)
{
    /// <summary>The answer as the model wrote it; none when none came.</summary>
    public string? Answer { get; init; }

    /// <summary>The kind of failure, never the words of the other side; none when it didn't fail.</summary>
    public string? Failure { get; init; }

    /// <summary>The true steps told.</summary>
    public int Found { get; init; }

    /// <summary>The true steps left out.</summary>
    public int Missing { get; init; }

    /// <summary>The steps made up.</summary>
    public int MadeUp { get; init; }
}
