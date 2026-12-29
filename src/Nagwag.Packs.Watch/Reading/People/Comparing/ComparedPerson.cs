using Nagwag.Packs.Watch.Reading.People.Looks;

namespace Nagwag.Packs.Watch.Reading.People.Comparing;

/// <summary>Somebody in a picture that is held against the list of those before, as the form has them.</summary>
/// <param name="Word">What to call them.</param>
/// <param name="Looks">What they look like.</param>
/// <param name="Match">Whether they are on the list.</param>
/// <param name="Like">The number of the one they look like there; none for any other answer.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
internal sealed record ComparedPerson(PersonWord Word, PersonLooks Looks, ListMatch Match, int? Like)
{
    /// <summary>
    /// The same person as the rest goes by them. An answer and a number that don't go together are a doubt.
    /// </summary>
    public DescribedPerson Describe() => new(Word, Looks, Match is ListMatch.OnTheList ? Like : null)
    {
        IsSomebodyElse = Match is ListMatch.SomebodyElse && Like is null
    };
}
