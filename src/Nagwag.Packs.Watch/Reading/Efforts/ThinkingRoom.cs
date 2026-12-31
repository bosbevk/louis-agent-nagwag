using Microsoft.Extensions.AI;

namespace Nagwag.Packs.Watch.Reading.Efforts;

/// <summary>
/// How many tokens a model may spend on thinking beside its answer, since a provider counts both to one limit. They
/// are as many as the framework gives an older Claude to think with, and what isn't spent isn't paid for.
/// </summary>
internal static class ThinkingRoom
{
    private const int Little = 2048;
    private const int Some = 4096;
    private const int Much = 8192;

    /// <summary>The tokens for this much thinking, on top of those for the answer; none without any.</summary>
    public static int TokensFor(ReasoningEffort effort) => effort switch
    {
        ReasoningEffort.None => 0,
        ReasoningEffort.Low => Little,
        ReasoningEffort.Medium => Some,
        _ => Much
    };
}
