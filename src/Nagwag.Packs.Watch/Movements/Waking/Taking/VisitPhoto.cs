using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Movements.Waking.Taking;

/// <summary>One photo of a visit, whether a model read it or not.</summary>
/// <param name="Number">Which one of the visit it is, counted from 1.</param>
/// <param name="At">When it was taken, in UTC, and when it came where the Eye didn't say.</param>
/// <param name="Photo">The photo as it was taken.</param>
/// <param name="Marks">Where a reading of it saw people and things; none when it wasn't read or gave no places.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record VisitPhoto(int Number, DateTimeOffset At, EyePhoto Photo, LabelledMarks? Marks = null);
