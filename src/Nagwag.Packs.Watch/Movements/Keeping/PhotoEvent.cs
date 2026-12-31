using Nagwag.Packs.Watch.Noticing;

namespace Nagwag.Packs.Watch.Movements.Keeping;

/// <summary>
/// What a kept photo was taken for: when that began, in UTC, and the sensors that noticed it, or that a person asked.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0046-dates-are-utc.md">the framework's ADR 0046: dates are UTC</seealso>
public sealed record PhotoEvent(DateTimeOffset At, NoticingSensors By)
{
    /// <summary>Whether a person asked for this photo, during an event or outside one.</summary>
    public bool IsAskedFor { get; init; }
}
