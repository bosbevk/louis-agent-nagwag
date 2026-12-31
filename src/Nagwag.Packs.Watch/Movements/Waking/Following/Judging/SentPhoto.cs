using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Judging;

/// <summary>One photo of a question about several.</summary>
/// <param name="Number">The number the model knows it by; none where it was given none.</param>
/// <param name="Photo">The photo.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record SentPhoto(long? Number, EyePhoto Photo);
