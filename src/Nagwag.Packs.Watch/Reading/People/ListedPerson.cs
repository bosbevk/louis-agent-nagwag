using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Messages.People;
using Nagwag.Packs.Watch.Messages.People.Holes;
using Nagwag.Packs.Watch.Reading.People.Looks;

namespace Nagwag.Packs.Watch.Reading.People;

/// <summary>Somebody of an earlier picture, whom a model may hold those in a new one against.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record ListedPerson(int Number, PersonWord Word, PersonLooks Looks)
{
    /// <summary>Their line on the list, in our own words alone.</summary>
    public string Tell()
    {
        var line = new ListedHoles(Number, string.Join(", ", [Word.Wire(), .. Looks.TellKnown()]));
        return MessageText.Format(PeopleMessage.Listed, line);
    }

    /// <summary>That it is somebody, for a log say, and nothing of them.</summary>
    public override string ToString() => nameof(ListedPerson);
}
