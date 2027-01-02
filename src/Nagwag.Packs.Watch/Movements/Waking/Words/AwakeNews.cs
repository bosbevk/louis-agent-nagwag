using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Reading.First;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Movements.Waking.Words;

/// <summary>One thing the person is told once the AI was to be woken: its words, or why there are none.</summary>
/// <param name="MovementAt">When the movement began that it is about, in UTC.</param>
/// <param name="Said">The AI's own words, cleaned and cut to their bound; none when the program speaks.</param>
/// <param name="Why">Why nobody can say what moved; none when that is known.</param>
/// <param name="EyeSaid">What the Eye said when it refused a photo, cleaned; none when it didn't.</param>
/// <param name="HasPhoto">Whether the photo it speaks of can be opened, so the person is offered it.</param>
/// <param name="Sees">
/// The people in the photo, when the AI had no word for them and the program tells of them itself; none otherwise.
/// </param>
/// <param name="Names">What those people are called, as far as they have a name; none otherwise.</param>
/// <param name="Doubts">
/// Whom the AI's words name too surely or leave out, though each only looks like one of before. The program says so
/// after those words; none when nobody is.
/// </param>
/// <param name="InFull">
/// All of the AI's own words, when those the person reads are only a part of them; none when they are all of them.
/// </param>
/// <param name="First">Who the first small copy of the visit's photo shows, told at once; none otherwise.</param>
/// <param name="PhotoAt">When the photo it is about was taken; none for a line without a photo.</param>
public sealed record AwakeNews(DateTimeOffset MovementAt, string? Said, NoLook? Why, string? EyeSaid = null,
    bool HasPhoto = false, PeopleSeen? Sees = null,
    IReadOnlyList<SeenPerson>? Names = null, Doubts? Doubts = null, string? InFull = null, FirstSight? First = null,
    DateTimeOffset? PhotoAt = null)
{
    /// <summary>The most people one sentence names. More are easier read as that there are more.</summary>
    private const int MostNamed = 3;

    /// <summary>
    /// Everybody in the photo the AI's words are about, so a name in them can be told by what somebody wears.
    /// </summary>
    public IReadOnlyList<SeenPerson> People { get; init; } = [];

    /// <summary>
    /// The program's own sentences for what happened in the visit, when the AI had no word for it; none otherwise.
    /// </summary>
    public string? Steps { get; init; }

    /// <summary>Whether those sentences only say what may be so: who may be there, or what is warned of.</summary>
    public bool IsUnsure { get; init; }

    /// <summary>
    /// Whether another look follows by itself after this one, so the line about a failed one may say so.
    /// </summary>
    public bool TriesAgain { get; init; }

    /// <summary>
    /// Whether this line asks the person if they want to see its photo. Every line with a photo offers it, asked or
    /// not.
    /// </summary>
    public bool Asks { get; init; }

    /// <summary>
    /// Whether the person was told of a newer photo already, so the line has to say that it is about one before that.
    /// </summary>
    public bool IsOlder { get; init; }

    /// <summary>
    /// When what stops the looking began, for a line that says once more that it still does; none for any other line.
    /// </summary>
    public DateTimeOffset? Since { get; init; }

    /// <summary>Whether it was seen in a set of photos that were read together, and not in a single one.</summary>
    public bool IsOfASet { get; init; }

    /// <summary>The time the person reads with it: its photo's, and without one the movement's.</summary>
    public DateTimeOffset At => PhotoAt ?? MovementAt;

    /// <summary>
    /// Whether the program's own sentence has their names: only when those are of everybody who was seen, or it would
    /// sound as if there is nobody else.
    /// </summary>
    public bool TellsNames => (Sees, Names?.Count) is
        (PeopleSeen.One, 1) or (PeopleSeen.MoreThanOne, >= 2 and <= MostNamed);

    /// <summary>
    /// Those the program's own words are about one by one: everybody it names, and beside a mere count whoever still
    /// has a sentence of their own to come.
    /// </summary>
    public IReadOnlyList<SeenPerson> NamesRead =>
        TellsNames ? Names! : [.. (Names ?? []).Where(person => person.HasUntoldSentence)];
}
