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
/// <param name="IsUnsure">
/// Whether they keep the number only since nothing in the picture says otherwise, so it may as well be somebody else,
/// and the person wasn't told of that doubt yet.
/// </param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record SeenPerson(int Number, PersonWord Word, PersonLooks Looks, bool IsAgain, bool IsUnsure = false)
{
    /// <summary>What they were read as in this picture, which may be another word than their name has.</summary>
    public PersonWord ReadAs { get; init; } = Word;

    /// <summary>
    /// Whether they came, new or back again, while others of the visit were known, and the person wasn't told of them.
    /// </summary>
    public bool CameUnheard { get; init; }

    /// <summary>
    /// Whether the person read their name since they came and there is no new doubt, so no doubt is said again.
    /// </summary>
    public bool IsStillHere { get; init; }

    /// <summary>Whether the person is only ever told that they look like that one, and never that it is them.</summary>
    public bool OnlyLooksAlike => IsAgain || IsUnsure;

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
        if (!OnlyLooksAlike) return TellName();

        var name = new NameHoles(Word.Wire(), Number);
        return MessageText.Format(PeopleMessage.NameAlike, name);
    }

    /// <summary>That it is somebody, for a log say, and nothing of them.</summary>
    public override string ToString() => nameof(SeenPerson);
}
