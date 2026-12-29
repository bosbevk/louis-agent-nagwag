using System.Text;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Messages.Open;
using Nagwag.Packs.Watch.Movements.Story.Things;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.Asking;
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

    /// <summary>Whether the AI says that its answer tells the person to get up and look.</summary>
    public bool GetUp { get; init; }

    /// <summary>The things on the safety list that an answer about its photo named, by our own word for each.</summary>
    public IReadOnlyList<WatchedThing> AnsweredThings { get; init; } = [];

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
    /// Whether the person hears something of its photo by this end alone: the AI's own word, or that the photo shows
    /// somebody.
    /// </summary>
    public bool TellsOfItsPhoto =>
        this is { Trouble: null, Reading: not null } &&
        (Finding is Turns.Finding.SomethingNew or Turns.Finding.CannotTell
            // Words that only point at something tell nothing, and the person then hears that it failed.
            ? (Marks ?? new LabelledMarks([])).TakeOutAll(Answer).EnumerateRunes().Any(Rune.IsLetterOrDigit)
            : MostPeople is PeopleSeen.One or PeopleSeen.MoreThanOne);

    /// <summary>The fault of the first closer look whose cut failed, by its name alone; none when none did.</summary>
    public string? CutFault { get; init; }

    /// <summary>What was wrong with the form when its photo couldn't be read; none when that isn't why.</summary>
    public FormFault? Refused { get; init; }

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
    public TurnEnd NoteAnswered(PictureAnswer answer) => this with
    {
        Answered = Math.Max(Answered, CountOf(answer.People)),
        AnsweredThings = answer.CanTell
            ? [.. AnsweredThings.Union(ThingWords.FindIn(answer.Answer))]
            : AnsweredThings
    };

    /// <summary>How many people an answer's word stands for.</summary>
    private static int CountOf(PeopleSeen people) => people switch
    {
        PeopleSeen.One => 1,
        PeopleSeen.MoreThanOne => 2,
        _ => 0
    };
}
