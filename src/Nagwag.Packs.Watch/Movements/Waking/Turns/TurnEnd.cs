using System.Text;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.Failures;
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
/// <param name="Answered">
/// The most people any answer about its photo said it shows: none of them, one, or two for more than one.
/// </param>
internal sealed record TurnEnd(Finding? Finding = null, string Answer = "", NoLook? Trouble = null,
    string? EyeSaid = null, EyePhoto? Seen = null, PictureReading? Reading = null,
    IReadOnlyList<SeenPerson>? Names = null, int Answered = 0)
{
    /// <summary>
    /// Where the people and things in its photo are, by their labels; none at all when the reader gives no places.
    /// </summary>
    public LabelledMarks? Marks { get; init; }

    /// <summary>Whether its photo is the newest of a set that was read together.</summary>
    public bool IsOfASet { get; init; }

    /// <summary>Room landmarks from this photo, in the same order as the people it lists.</summary>
    public IReadOnlyList<string?> Landmarks { get; init; } = [];

    /// <summary>What the reader answered to the AI's own questions about its photo, in the reader's words.</summary>
    public IReadOnlyList<string> Answers { get; init; } = [];

    /// <summary>
    /// Whether its photo shows somebody with an unsure number, or who came while others were known. Of both the person
    /// has to hear, however many people they were told of.
    /// </summary>
    public bool HasNewsOfSomebody => Names?.Any(person => person.IsUnsure || person.CameUnheard) is true;

    /// <summary>
    /// Whether the visit is followed step by step, so whoever is new was told of by that and by no count of people.
    /// </summary>
    public bool IsFollowed { get; init; }

    /// <summary>
    /// Whether something moved or a newer photo had news while the AI answered, so its words are about before that.
    /// </summary>
    public bool IsOlder { get; init; }

    /// <summary>
    /// Whether the person knows of that already, so its words are kept with the event and not shown. A warning is shown
    /// all the same, and so is the first word about somebody.
    /// </summary>
    public bool IsPast { get; init; }

    /// <summary>Whether somebody who counts as there wasn't in its photo, so that doesn't show everybody.</summary>
    public bool MissesSomebody { get; init; }

    /// <summary>Whether the person finder looked at its photo and saw nobody, and nothing faint either.</summary>
    public bool IsEmptyToTheFinder { get; init; }

    /// <summary>
    /// Whether the person hears something of its photo by this end alone: the AI's own word, or that the photo shows
    /// somebody. Words that only point at something tell nothing, and the person then hears that it failed.
    /// </summary>
    public bool TellsOfItsPhoto =>
        this is { Trouble: null, Reading: not null } &&
        (Finding is Turns.Finding.SomethingNew or Turns.Finding.CannotTell
            ? (Marks ?? new LabelledMarks([])).TakeOutAll(Answer).EnumerateRunes().Any(Rune.IsLetterOrDigit)
            : MostPeople is PeopleSeen.One or PeopleSeen.MoreThanOne);

    /// <summary>The fault of the first closer look whose cut failed, by its name alone; none when none did.</summary>
    public string? CutFault { get; init; }

    /// <summary>What was wrong with the form when its photo couldn't be read; none when that isn't why.</summary>
    public FormFault? Refused { get; init; }

    /// <summary>What such a form held, by its parts' names and counts alone; none when nobody looked closer.</summary>
    public string? RefusedShape { get; init; }

    /// <summary>What was wrong with the form of its photo, for the log, whether it could be used or not.</summary>
    public IReadOnlyList<FormFault> FormFaults => Refused is { } fault ? [fault] : Reading?.Faults ?? [];

    /// <summary>
    /// The people its photo shows, by the reader's count, its list or an answer about it, whichever says most.
    /// </summary>
    public PeopleSeen MostPeople =>
        LookReading.CountMost(Reading?.People ?? PeopleSeen.CannotTell, Math.Max(Names?.Count ?? 0, Answered));

    /// <summary>
    /// The same end with what one more answer saw. It only ever adds: nobody seen, or a picture that didn't let it
    /// tell, changes nothing.
    /// </summary>
    public TurnEnd NoteAnswered(PeopleSeen people) => this with { Answered = Math.Max(Answered, CountOf(people)) };

    /// <summary>How many people an answer's word stands for.</summary>
    private static int CountOf(PeopleSeen people) => people switch
    {
        PeopleSeen.One => 1,
        PeopleSeen.MoreThanOne => 2,
        _ => 0
    };
}
