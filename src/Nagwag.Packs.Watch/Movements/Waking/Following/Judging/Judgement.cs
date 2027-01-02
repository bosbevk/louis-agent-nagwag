using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Judging;

/// <summary>What the program made of one answer about who is there.</summary>
/// <param name="Verdict">The verdict, as the log and a test's record have it.</param>
/// <param name="Look">The same with whom it is about, which decides what may be told.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record Judgement(WatchVerdict Verdict, WeighedLook Look);
