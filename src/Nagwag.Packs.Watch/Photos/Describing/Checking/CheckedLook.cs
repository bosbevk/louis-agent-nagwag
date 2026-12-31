using Nagwag.Packs.Watch.Reading.People;

namespace Nagwag.Packs.Watch.Photos.Describing.Checking;

/// <summary>A description of a photo that was held against the person finder.</summary>
/// <param name="Look">What is left of the description.</param>
/// <param name="WhoSaidWhat">What each of the two said of people, for the AI that answers.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record CheckedLook(LookReading Look, string WhoSaidWhat);
