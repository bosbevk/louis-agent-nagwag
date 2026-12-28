using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Reading.People;

namespace Nagwag.Packs.Watch.Movements.Waking.Turns;

/// <summary>How a turn of the AI ended.</summary>
/// <param name="Finding">What it said it came to; none when it never said.</param>
/// <param name="Answer">Its answer for the person, as it wrote it.</param>
/// <param name="Trouble">Why its look showed nothing; none when it saw a photo's reading, or never looked.</param>
/// <param name="EyeSaid">What the Eye said when it refused the photo; none when it didn't.</param>
/// <param name="Seen">The photo of this turn that was read; none when none was.</param>
/// <param name="Reading">What the reader made of that photo, which code goes by whatever the AI came to.</param>
/// <param name="Names">
/// What the people in it are called, as far as they were listed. Nobody is told of by these alone.
/// </param>
internal sealed record TurnEnd(Finding? Finding = null, string Answer = "", NoLook? Trouble = null,
    string? EyeSaid = null, EyePhoto? Seen = null, PictureReading? Reading = null,
    IReadOnlyList<SeenPerson>? Names = null)
{
    /// <summary>
    /// Where the people and things in its photo are, by their labels; none at all when the reader gives no places.
    /// </summary>
    public LabelledMarks? Marks { get; init; }

    /// <summary>Whether its photo shows somebody with an unsure number, which the person has to hear.</summary>
    public bool HasUnsure => Names?.Any(person => person.IsUnsure) is true;

    /// <summary>The people its photo shows, by the reader's count or its list, whichever says more.</summary>
    public PeopleSeen MostPeople =>
        LookReading.CountMost(Reading?.People ?? PeopleSeen.CannotTell, Names?.Count ?? 0);
}
