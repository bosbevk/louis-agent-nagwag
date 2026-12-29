using Nagwag.Packs.Watch.Movements.Waking.Words;

namespace Nagwag.Packs.Watch.Movements.Waking.Missing;

/// <summary>How the looks the program makes by itself went in this chat. Every time is in UTC.</summary>
/// <param name="SawAt">When the photo of the last look that worked was taken; none when none worked yet.</param>
/// <param name="FailedAt">When the newest look failed; none when it worked, or when there was none.</param>
/// <param name="Why">Why that one failed.</param>
/// <param name="TriesAgain">Whether another look follows the failed one by itself.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record LookingState(DateTimeOffset? SawAt, DateTimeOffset? FailedAt, NoLook? Why, bool TriesAgain);
