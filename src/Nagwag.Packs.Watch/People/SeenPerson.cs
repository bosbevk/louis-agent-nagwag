using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Marks.Telling;
using Nagwag.Packs.Watch.Messages.People;
using Nagwag.Packs.Watch.Messages.People.Holes;
using Nagwag.Packs.Watch.People.Knowing;
using Nagwag.Packs.Watch.Reading.First;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.People.Postures;

namespace Nagwag.Packs.Watch.People;

/// <summary>Somebody in a picture, by the number the chat gave them.</summary>
/// <param name="Number">
/// That number, which nobody else gets while the chat runs; none while a second picture has to say who they are.
/// </param>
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
public sealed record SeenPerson(int? Number, PersonWord Word, PersonLooks Looks, bool IsAgain, bool IsUnsure = false)
{
    /// <summary>What they were read as in this picture, which may be another word than their name has.</summary>
    public PersonWord ReadAs { get; init; } = Word;

    /// <summary>How they hold themselves in this picture, and never as an earlier one had it.</summary>
    public PersonPosture Posture { get; init; } = PersonPosture.CannotTell;

    /// <summary>
    /// Whether they came, new or back again, while others of the visit were known, and the person wasn't told of them.
    /// </summary>
    public bool CameUnheard { get; init; }

    /// <summary>
    /// Whether the person read their name since they came and there is no new doubt, so no doubt is said again.
    /// </summary>
    public bool IsStillHere { get; init; }

    /// <summary>
    /// The names of those they may be while they have no number, such as "man 1 or man 3"; none when each of those is
    /// called something they surely aren't, as a man is beside a woman.
    /// </summary>
    public string? MayBe { get; init; }

    /// <summary>
    /// Whether they are new in this picture, after the person was told that they may be one of before.
    /// </summary>
    public bool HasWaited { get; init; }

    /// <summary>The names the person was told then; none when there were none to tell.</summary>
    public string? IsNot { get; init; }

    /// <summary>
    /// Whether the picture doesn't show if this is a person or an animal. They have no number, and count as somebody.
    /// </summary>
    public bool MayBeAnimal { get; init; }

    /// <summary>Where in the picture they are; none when no place was given.</summary>
    public FirstPlace? Where { get; init; }

    /// <summary>Why they have their number, or none yet, for the log.</summary>
    public NumberReason Why { get; init; }

    /// <summary>
    /// Who they are among those with no number yet, or were until this picture; none for anybody else.
    /// </summary>
    internal Stranger? Stranger { get; init; }

    /// <summary>Whether the person is only ever told that they look like that one, and never that it is them.</summary>
    public bool OnlyLooksAlike => IsAgain || IsUnsure;

    /// <summary>
    /// Whether a sentence of their own says who they are: that they may be one of before, or that they aren't.
    /// </summary>
    public bool HasOwnSentence => HasWaited || Number is null;

    /// <summary>Whether the person has yet to read that sentence.</summary>
    public bool HasUntoldSentence => HasWaited || (Number is null && CameUnheard);

    /// <summary>
    /// What everybody calls them, on a photo too, such as "man 1", or only "man" while they have no number. A doubt
    /// about it isn't in it: that is told in words.
    /// </summary>
    public string TellName()
    {
        if (MayBeAnimal) return MessageText.Format(PeopleMessage.PersonOrAnimal);
        if (Number is not { } number) return Word.Wire();

        var name = new NameHoles(Word.Wire(), number);
        return MessageText.Format(PeopleMessage.Name, name);
    }

    /// <summary>What stands under their name on a photo.</summary>
    public PlateWords TellPlate() => new(Looks.TellClothing(), Posture.TellOnPhoto());

    /// <summary>That it is somebody, for a log say, and nothing of them.</summary>
    public override string ToString() => nameof(SeenPerson);
}
