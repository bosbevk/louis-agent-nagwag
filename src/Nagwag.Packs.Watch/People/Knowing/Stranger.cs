using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Messages.People;
using Nagwag.Packs.Watch.Messages.People.Holes;
using Nagwag.Packs.Watch.Reading.People;

namespace Nagwag.Packs.Watch.People.Knowing;

/// <summary>
/// Somebody whom one picture showed to be nobody it knows, though they may be one of the visit. They have no number
/// until another clear picture says who they are.
/// </summary>
/// <param name="first">How that picture showed them.</param>
/// <param name="mayBe">Whom they may be; nobody for what may be an animal.</param>
/// <param name="fitsNobody">
/// Whether they wait since they fit nobody, though the reader never said that they are somebody else.
/// </param>
/// <param name="isLightUnsettled">Whether that picture's light hadn't settled.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed class Stranger(DescribedPerson first, IReadOnlyList<KnownPerson> mayBe, bool fitsNobody = false,
    bool isLightUnsettled = false)
{
    /// <summary>Whether they are new once a second picture shows nobody whom they fit either.</summary>
    public bool FitsNobody { get; } = fitsNobody;

    /// <summary>What they are called while they wait.</summary>
    public PersonWord Word => first.Word;

    /// <summary>How they looked and where they were, to find them again. The number in it is nobody's.</summary>
    public KnownPerson Seen { get; } = new(new ListedPerson(0, first.Word, first.Looks), isLightUnsettled);

    /// <summary>Whom they may be.</summary>
    public IReadOnlyList<KnownPerson> MayBe { get; } = mayBe;

    /// <summary>Whether the person was told of them.</summary>
    public bool WasTold { get; private set; }

    /// <summary>The person was told of them.</summary>
    public void NoteTold() => WasTold = true;

    /// <summary>
    /// The names of those they may be, such as "man 1 or man 3". A woman may be man 1, since a reader gets that word
    /// wrong too, but nobody is told so: with nobody else to name there are none.
    /// </summary>
    public string? TellMayBe()
    {
        var names = MayBe.Where(person => person.MayBeCalled(Word)).Select(person => person.First)
            .OrderBy(person => person.Number).Select(person => new NameHoles(person.Word.Wire(), person.Number))
            .Select(name => MessageText.Format(PeopleMessage.Name, name)).ToList();
        if (names.Count <= 1) return names.SingleOrDefault();

        var several = new OrLastHoles(string.Join(", ", names[..^1]), names[^1]);
        return MessageText.Format(PeopleMessage.OrLast, several);
    }
}
