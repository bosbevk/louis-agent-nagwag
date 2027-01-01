using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Reading.People;

namespace Nagwag.Packs.Watch.People.Knowing;

/// <summary>
/// Somebody with a number, as far as they are remembered: how they looked, and whether they are here now.
/// </summary>
/// <param name="first">How they were first read, with their number and the word it goes with.</param>
/// <param name="isLightUnsettled">Whether that picture's light hadn't settled, so its colours may be wrong.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed class KnownPerson(ListedPerson first, bool isLightUnsettled = false)
{
    /// <summary>
    /// How many choices of a picture have to say something to know somebody by it, or they could be taken for almost
    /// anybody. With fewer, the picture is a poor one of them.
    /// </summary>
    private const int LeastTelling = 2;

    /// <summary>How they looked when the person was last told that they only may be this one.</summary>
    private ListedPerson? _toldLike;

    /// <summary>Whether that was since they came, with nobody seeing them leave.</summary>
    private bool _wasDoubtToldHere;

    /// <summary>Whether the last picture left a doubt that the person wasn't told of.</summary>
    private bool _isDoubtOpen;

    /// <summary>Whether the last clear picture didn't show them, though nobody says yet that they have gone.</summary>
    private bool _isMissed;

    /// <summary>Whether a photo since they were last seen showed nobody at all.</summary>
    private bool _wasNobodyThere;

    /// <summary>Their number, their word, and the looks they are known by.</summary>
    public ListedPerson First { get; private set; } = first;

    /// <summary>
    /// Whether all that is known of their looks comes from a light that hadn't settled. It speaks against nobody, and
    /// the first clear picture in settled light takes its place.
    /// </summary>
    public bool AreLooksUnsettled { get; private set; } = isLightUnsettled;

    /// <summary>Where they are, as far as the last clear picture says.</summary>
    public Whereabouts Whereabouts { get; private set; }

    /// <summary>Where in the picture they were last; none when no place was given.</summary>
    public ViewArea? Area { get; private set; }

    /// <summary>Whether the person read their name since they came.</summary>
    public bool WasToldHere { get; private set; }

    /// <summary>Whether a picture shows too little of somebody to know them by.</summary>
    public static bool IsPoor(DescribedPerson person) => person.Looks.CountTelling() < LeastTelling;

    /// <summary>Whether they are here, with no doubt about that which the person has yet to read.</summary>
    public bool IsSurelyHere => Whereabouts is Whereabouts.Here && !_isDoubtOpen;

    /// <summary>They are in the picture, so they are here.</summary>
    /// <param name="person">How they are in it.</param>
    /// <param name="area">Where they are in it; none when no place was given.</param>
    /// <param name="isDoubted">Whether it only may be them.</param>
    /// <param name="isInUnsettledLight">
    /// Whether the picture's light hadn't settled, so it says only where they are.
    /// </param>
    public void See(DescribedPerson person, ViewArea? area, bool isDoubted = false, bool isInUnsettledLight = false)
    {
        Whereabouts = Whereabouts.Here;
        Area = area ?? Area;
        if (isInUnsettledLight) return;

        (_isDoubtOpen, _isMissed, _wasNobodyThere) = (isDoubted, false, false);
        // Nothing sure was known of them until now, so nobody could be held against them.
        if (First.Looks.CountTelling() > 0 && (!AreLooksUnsettled || IsPoor(person))) return;

        First = First with { Looks = person.Looks };
        AreLooksUnsettled = false;
    }

    /// <summary>
    /// They aren't here any more. Whoever comes back may be somebody else, so a doubt is news again then.
    /// </summary>
    public void Leave(Whereabouts whereabouts)
    {
        (Whereabouts, WasToldHere, _wasDoubtToldHere) = (whereabouts, false, false);
        Area = null;
    }

    /// <summary>The person read their name.</summary>
    public void NoteTold(SeenPerson person)
    {
        WasToldHere = true;
        NoteDoubt(person);
    }

    /// <summary>
    /// The person was told of them as somebody who may be this one. Of whoever stayed no doubt was said, so that
    /// changes nothing.
    /// </summary>
    public void NoteDoubt(SeenPerson person)
    {
        if (!person.OnlyLooksAlike || person.IsStillHere) return;

        _toldLike = new ListedPerson(First.Number, person.ReadAs, person.Looks);
        (_wasDoubtToldHere, _isDoubtOpen) = (true, false);
    }

    /// <summary>
    /// Whether nothing speaks against it that this is them: the words may be the same person's, and no more looks
    /// differ than are the same.
    /// </summary>
    public bool Allows(DescribedPerson person) =>
        MayBeCalled(person.Word) && !LeftInAnotherTop(person) &&
        (!person.Looks.SpeakAgainst(First.Looks) || StaysInTheirColour(person));

    /// <summary>
    /// Whether both the word and the looks speak against it, each read clearly, or whether they went and this one came
    /// in another top. A word or a look alone may be read wrong, and so may any look in a light that hadn't settled.
    /// </summary>
    public bool IsClearlyNot(DescribedPerson person) => !AreLooksUnsettled &&
        ((!MayBeCalled(person.Word) && person.Looks.SpeakAgainst(First.Looks)) || LeftInAnotherTop(person));

    /// <summary>Whether their looks alone know them again, by the easier rules.</summary>
    public bool Fits(DescribedPerson person) => !IsPoor(person) && MayBeCalled(person.Word) &&
                                                person.Looks.SpeakFor(First.Looks, isNearAllowed: true) &&
                                                !LeftInAnotherTop(person);

    /// <summary>
    /// Whether a picture since they were last seen was without them, or they aren't here any more, and this one wears
    /// plainly something else.
    /// </summary>
    public bool LeftInAnotherTop(DescribedPerson person) =>
        (_isMissed || _wasNobodyThere || Whereabouts is not Whereabouts.Here) &&
        person.Looks.WearsAnotherTop(First.Looks);

    /// <summary>
    /// Whether they were in the last clear picture too, with no doubt the person has yet to read, and this one may
    /// well wear the same top.
    /// </summary>
    public bool StaysInTheirTop(DescribedPerson person) =>
        IsSurelyHere && !_isMissed && MayBeCalled(person.Word) &&
        person.Looks.WearsTheSameTop(First.Looks);

    /// <summary>
    /// Whether they were in the last clear picture too, and this one wears a top in their very colour. A reading may
    /// call that a shirt in one picture and a dress in the next.
    /// </summary>
    private bool StaysInTheirColour(DescribedPerson person) =>
        IsSurelyHere && !_isMissed && MayBeCalled(person.Word) && person.Looks.WearsItsColour(First.Looks);

    /// <summary>A clear picture showed everybody, and not them.</summary>
    public void Miss() => _isMissed = true;

    /// <summary>
    /// A photo that no look goes by showed nobody. That alone raises no doubt of whoever wears the same again.
    /// </summary>
    public void NoteNobody() => _wasNobodyThere = true;

    /// <summary>
    /// Whether it is no news that this may be them: when it can be nobody else and they surely look so, or still wear
    /// that colour, or when the person was told of the doubt since they came and they don't clearly look otherwise now.
    /// </summary>
    /// <param name="person">How they are in this picture.</param>
    /// <param name="isNamed">Whether the reader named them, or they are the only one who is there.</param>
    public bool IsNoNews(DescribedPerson person, bool isNamed) =>
        (isNamed && (IsSure(First, person) || (_toldLike is { } told && IsSure(told, person)) ||
                     StaysInTheirColour(person))) ||
        (_wasDoubtToldHere && (IsSure(First, person) || LooksAsTold(person)));

    /// <summary>Whether they look near enough to how they did when the person was told of the doubt.</summary>
    private bool LooksAsTold(DescribedPerson person) => _toldLike is { } told &&
        (MayBeCalled(person.Word) || person.Word == told.Word) && !person.Looks.SpeakAgainst(told.Looks);

    /// <summary>
    /// Whether they may be called this now. A person may turn out a man, and a man may be read too poorly for more
    /// than a person. A man never turns out a woman.
    /// </summary>
    public bool MayBeCalled(PersonWord now) =>
        First.Word == now || First.Word is PersonWord.Person || now is PersonWord.Person;

    /// <summary>
    /// Whether they look like this without any of the easier rules. A man who stays may be read as only a person from
    /// one picture to the next, and that says nothing against him.
    /// </summary>
    private bool IsSure(ListedPerson known, DescribedPerson person) =>
        (known.Word == person.Word || known.Word is PersonWord.Person ||
         (person.Word is PersonWord.Person && IsSurelyHere)) &&
        !IsPoor(person) && known.Looks.CountTelling() >= LeastTelling &&
        person.Looks.SpeakFor(known.Looks, isNearAllowed: false) && !person.Looks.WearsAnotherTop(known.Looks);
}
