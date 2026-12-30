using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.People.Postures;

namespace Nagwag.Packs.Watch.Reading.People;

/// <summary>Somebody a model saw in a picture, in the form's own choices.</summary>
/// <param name="Word">What to call them.</param>
/// <param name="Looks">What they look like.</param>
/// <param name="Like">
/// The number of the one on the list they look like; none when it can't tell, when it is somebody else, or when it was
/// sent no list.
/// </param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record DescribedPerson(PersonWord Word, PersonLooks Looks, int? Like)
{
    /// <summary>Whether the picture clearly shows somebody who isn't on the list. In doubt it never does.</summary>
    public bool IsSomebodyElse { get; init; }

    /// <summary>
    /// Whether the picture doesn't show if this is a person or an animal. They count as somebody, and are never held
    /// against anybody of before.
    /// </summary>
    public bool IsUnclear { get; init; }

    /// <summary>How they hold themselves in this one picture; that it can't tell where nobody asked.</summary>
    public PersonPosture Posture { get; init; } = PersonPosture.CannotTell;

    /// <summary>That it is somebody, for a log say, and nothing of them.</summary>
    public override string ToString() => nameof(DescribedPerson);
}
