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
    /// <summary>How many of them are people.</summary>
    public int People => All.Count(IsSomebody);

    /// <summary>Whether anything here was given a letter.</summary>
    public bool HasLetters => People < All.Count;

    /// <summary>The letters that stand for a thing.</summary>
    private IReadOnlyList<string> Letters => [.. All.Where(mark => !IsSomebody(mark)).Select(mark => mark.Label)];

    /// <summary>
    /// Where in the photo this label points; none for one that nothing there was given. Somebody who only looks like
    /// one of before is found by the plain name too.
    /// </summary>
    public ViewArea? FindPlace(string label) => FindMark(label)?.Mark.Area;

    /// <summary>The mark this label stands beside, found as its place is.</summary>
    public LabelledMark? FindMark(string label)
    {
        var asked = Plain(label);
        return All.FirstOrDefault(mark => Plain(mark.Label).Equals(asked, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Every label in one line, people first.</summary>
    public string TellLabels() => string.Join(", ", All.Select(mark => mark.Label));

    /// <summary>One line for each thing, with its letter, what it is and why it is worth a look.</summary>
    public IReadOnlyList<string> TellThings() =>
        [.. All.Where(mark => !IsSomebody(mark)).Select(TellThing)];

    /// <summary>
    /// These words with only those letters in brackets that a thing here was given. When nothing was given one, such a
    /// letter points at nothing and is a word like any other, here and in the next two.
    /// </summary>
    public string TakeOutUnknown(string words) => HasLetters ? LabelsSaid.TakeOut(words, Letters) : words;

    /// <summary>These words with no letter in brackets, for where this photo isn't seen.</summary>
    public string TakeOutAll(string words) => HasLetters ? LabelsSaid.TakeOut(words, []) : words;

    /// <summary>These words, which were cut short, without a pointer that lost its end.</summary>
    public string TakeOutHalf(string words) => HasLetters ? LabelsSaid.TakeOutHalf(words) : words;

    /// <summary>Those the person sees on the photo: everybody, and each thing these words point at.</summary>
    public LabelledMarks KeepTold(string words)
    {
        var said = LabelsSaid.Find(words);
        return new LabelledMarks([.. All.Where(mark => IsSomebody(mark) || said.Contains(mark.Label))]);
    }

    /// <summary>The line for one thing.</summary>
    private static string TellThing(LabelledMark mark)
    {
        var thing = new ThingHoles(mark.Label, mark.Mark.Name, mark.Mark.Why);
        return MessageText.Format(MarkMessage.Thing, thing);
    }

    /// <summary>
    /// A label without the question mark of somebody who only looks like one of before or has no number yet.
    /// </summary>
    private static string Plain(string label) => label.Trim().TrimEnd('?', ' ');

    /// <summary>Whether this mark is round a person.</summary>
    private static bool IsSomebody(LabelledMark mark) => mark.Mark.PersonAt is not null;
}
