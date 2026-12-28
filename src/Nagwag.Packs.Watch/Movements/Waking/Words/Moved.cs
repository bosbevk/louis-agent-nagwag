using Nagwag.Packs.Watch.Noticing;

namespace Nagwag.Packs.Watch.Movements.Waking.Words;

/// <summary>One movement the AI is told of: when it began, in UTC, and which sensors noticed it.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0046-dates-are-utc.md">the framework's ADR 0046: dates are UTC</seealso>
public sealed record Moved(DateTimeOffset At, NoticingSensors By);
