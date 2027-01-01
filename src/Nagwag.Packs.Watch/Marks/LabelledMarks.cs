using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks.Telling;
using Nagwag.Packs.Watch.Messages.Marks;
using Nagwag.Packs.Watch.Messages.Marks.Holes;

namespace Nagwag.Packs.Watch.Marks;

/// <summary>The marks of one photo by their labels: people by their names, and everything else by a letter.</summary>
/// <param name="All">Each of them, people first.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
public sealed record LabelledMarks(IReadOnlyList<LabelledMark> All)
{
    /// <summary>What each thing is called that the reader named and that has no mark.</summary>
    public IReadOnlyList<string> Unplaced { get; init; } = [];

    /// <summary>Where the reader saw an animal, whether or not the person was told of it.</summary>
    public IReadOnlyList<ViewArea> Animals { get; init; } = [];

    /// <summary>What each marked thing is called, everybody left out.</summary>
    public IReadOnlyList<string> Things => [.. All.Where(mark => !IsSomebody(mark)).Select(mark => mark.Mark.Name)];

    /// <summary>
    /// These marks with the labels of these people and what stands under each, in the order of the reading's list.
    /// </summary>
    public static LabelledMarks Of(PhotoMarks marks, IReadOnlyList<string> people,
        IReadOnlyList<PlateWords>? plates = null) =>
        new(marks.AreFound
            ? LabelledMark.LabelFound(marks, people, plates)
            : LabelledMark.LabelAll(marks, people, plates))
        {
            Unplaced = marks.Unplaced,
            Animals = [.. marks.Marks.Where(mark => mark.Kind is MarkKind.Animal).Select(mark => mark.Area)],
            AreFound = marks.AreFound
        };

    /// <summary>
    /// Whether these are the person finder's own boxes. None has a letter, so the AI can't point at one in its words.
    /// </summary>
    public bool AreFound { get; init; }

    /// <summary>How many of them are people.</summary>
    public int People => Somebody.Count;

    /// <summary>Those of them that are people.</summary>
    public IReadOnlyList<LabelledMark> Somebody => [.. All.Where(IsSomebody)];

    /// <summary>These marks with the boxes of these people before them.</summary>
    public LabelledMarks Add(IReadOnlyList<LabelledMark> people) => this with { All = [.. people, .. All] };

    /// <summary>Whether anything here was given a letter.</summary>
    public bool HasLetters => All.Any(HasLetter);

    /// <summary>The letters that were given.</summary>
    private IReadOnlyList<string> Letters => [.. All.Where(HasLetter).Select(mark => mark.Label)];

    /// <summary>Where in the photo this label points; none for one that nothing there was given.</summary>
    public ViewArea? FindPlace(string label) => FindMark(label)?.Mark.Area;

    /// <summary>The mark this label stands beside, found as its place is.</summary>
    public LabelledMark? FindMark(string label)
    {
        var asked = label.Trim();
        return All.FirstOrDefault(mark => mark.Label.Equals(asked, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Every label in one line, people first. A thing only the finder saw isn't named, or the AI might tell of it.
    /// </summary>
    public string TellLabels() => string.Join(", ",
        All.Where(mark => !AreFound || mark.Mark.Kind is not MarkKind.Thing).Select(mark => mark.Label));

    /// <summary>One line for each with a letter, with that letter, what it is and why it is worth a look.</summary>
    /// <param name="byLetter">Whether they stand on the photo. When they don't, their lines have no letter.</param>
    public IReadOnlyList<string> TellThings(bool byLetter = true) =>
        [.. All.Where(HasLetter).Select(mark => TellThing(mark, byLetter))];

    /// <summary>
    /// These words with only those letters in brackets that a thing here was given. When nothing was given one, such a
    /// letter points at nothing and is a word like any other, here and in the next two.
    /// </summary>
    public string TakeOutUnknown(string words) => HasLetters ? LabelsSaid.TakeOut(words, Letters) : words;

    /// <summary>These words with no letter in brackets, for where this photo isn't seen.</summary>
    public string TakeOutAll(string words) => HasLetters ? LabelsSaid.TakeOut(words, []) : words;

    /// <summary>These words, which were cut short, without a pointer that lost its end.</summary>
    public string TakeOutHalf(string words) => HasLetters ? LabelsSaid.TakeOutHalf(words) : words;

    /// <summary>
    /// Those the person sees on the photo: everybody, and each thing these words point at or name. A thing they name
    /// that has no mark stays among those without one. Of the finder's own boxes all stay.
    /// </summary>
    public LabelledMarks KeepTold(string words)
    {
        if (AreFound) return this;

        var said = LabelsSaid.Find(words);
        return new LabelledMarks([
            .. All.Where(mark => IsSomebody(mark) || said.Contains(mark.Label) ||
                                 LabelsSaid.Names(words, mark.Mark.Name))
        ])
        {
            Unplaced = [.. Unplaced.Where(name => LabelsSaid.Names(words, name))],
            Animals = Animals
        };
    }

    /// <summary>The line for one thing.</summary>
    private static string TellThing(LabelledMark mark, bool byLetter)
    {
        if (!byLetter)
        {
            var unmarked = new UnmarkedThingHoles(mark.Mark.Name, mark.Mark.Why);
            return MessageText.Format(MarkMessage.UnmarkedThing, unmarked);
        }

        var thing = new ThingHoles(mark.Label, mark.Mark.Name, mark.Mark.Why);
        return MessageText.Format(MarkMessage.Thing, thing);
    }

    /// <summary>Whether this mark has a letter: a thing, or somebody the reader's list left out.</summary>
    private bool HasLetter(LabelledMark mark) => !AreFound && mark.Mark.PersonAt is null;

    /// <summary>Whether this mark is round a person, listed or not.</summary>
    private static bool IsSomebody(LabelledMark mark) => mark.Mark.Kind.IsPerson();
}
