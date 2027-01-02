using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Maybe.Late;

/// <summary>Whom the person finder is sure of in a photo that nobody was told of in time.</summary>
/// <param name="Photo">That very photo.</param>
/// <param name="People">Everybody it is sure of there.</param>
/// <param name="Verdict">What its set came to with them; none when no set had it.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record LatePerson(EyePhoto Photo, IReadOnlyList<FoundPerson> People, WatchVerdict? Verdict)
{
    /// <summary>Those of them whom the person wasn't told of yet, whom the line is about.</summary>
    public IReadOnlyList<FoundPerson> New { get; init; } = People;
}
