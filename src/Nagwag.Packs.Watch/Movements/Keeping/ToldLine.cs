using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Movements.Keeping;

/// <summary>One line the person read about an event.</summary>
/// <param name="At">The time they read with it, in UTC.</param>
/// <param name="Sentence">Its words, as they read them.</param>
/// <param name="InFull">All that was seen, when those words are only a part of it.</param>
/// <param name="Photo">The photo it speaks of; none when it has none.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0046-dates-are-utc.md">the framework's ADR 0046: dates are UTC</seealso>
public sealed record ToldLine(DateTimeOffset At, string Sentence, string? InFull, EyePhoto? Photo)
{
    /// <summary>Whether it is only kept, and the person never read it.</summary>
    public bool IsAside { get; init; }
}
