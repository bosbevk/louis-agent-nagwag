using Nagwag.Devices.Contract.Health.Reporting;

namespace Nagwag.Bench.Cli.Opening;

/// <summary>What one read of an Eye's health brought.</summary>
/// <param name="Health">The health; none when it couldn't be read.</param>
/// <param name="Line">What the person is told of it, or that it couldn't be read.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
public sealed record HealthRead(HealthReply? Health, string Line)
{
    /// <summary>
    /// Whether this may be the Eye of an earlier read: both name the same pretend parts, or neither could be read. An
    /// Eye changes its state and its parts' conditions by itself, so those tell nothing.
    /// </summary>
    public bool IsSameEyeAs(HealthRead earlier) => (Health, earlier.Health) switch
    {
        (null, null) => true,
        ({ } now, { } then) => now.PretendParts.SequenceEqual(then.PretendParts),
        _ => false
    };
}
