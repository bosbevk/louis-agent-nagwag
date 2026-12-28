namespace Nagwag.Packs.Watch.Movements;

/// <summary>
/// What the camera was used for because something moved: which movement, how its one photo ended, and when. Both times
/// are in UTC by this computer's clock, never the Eye's.
/// </summary>
/// <param name="MovementAt">When the movement began, also when its second sensor came later.</param>
/// <param name="End">How the photo ended.</param>
/// <param name="EndedAt">When that was known.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record PhotoUse(DateTimeOffset MovementAt, PhotoEnd End, DateTimeOffset EndedAt);
