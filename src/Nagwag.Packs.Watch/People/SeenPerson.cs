using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Messages.People;
using Nagwag.Packs.Watch.Messages.People.Holes;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Looks;

namespace Nagwag.Packs.Watch.People;

/// <summary>Somebody in a picture, by the number the chat gave them.</summary>
/// <param name="Number">That number, which nobody else gets while the chat runs.</param>
/// <param name="Word">What they were called when they got it, which never changes.</param>
/// <param name="Looks">What they look like in this picture.</param>
/// <param name="IsAgain">
/// Whether they only look like somebody the person read of by this name, which is never certain.
/// </param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record SeenPerson(int Number, PersonWord Word, PersonLooks Looks, bool IsAgain)
{
    /// <summary>What everybody calls them, such as "man 1".</summary>
    public string TellName()
    {
        var name = new NameHoles(Word.Wire(), Number);
        return MessageText.Format(PeopleMessage.Name, name);
    }

    /// <summary>
    /// The words beside their mark on a photo: their name, with a question mark when they only look like one of before.
    /// </summary>
    public string TellLabel()
    {
        if (!IsAgain) return TellName();

        var name = new NameHoles(Word.Wire(), Number);
        return MessageText.Format(PeopleMessage.NameAlike, name);
    }

    /// <summary>That it is somebody, for a log say, and nothing of them.</summary>
    public override string ToString() => nameof(SeenPerson);
}
