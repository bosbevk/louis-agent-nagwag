namespace Nagwag.Packs.Watch.Marks;

/// <summary>A mark with the words that stand beside it on the photo.</summary>
/// <param name="Mark">The mark.</param>
/// <param name="Label">A person's name from the chat, or a letter for anything else.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record LabelledMark(PhotoMark Mark, string Label)
{
    /// <summary>
    /// Labels the marks of one photo: each person by their name, and everything else from A on. A person's mark whose
    /// name isn't among these is left out.
    /// </summary>
    /// <param name="marks">The photo's marks.</param>
    /// <param name="people">Each listed person's name, in the order of the reading's list.</param>
    public static IReadOnlyList<LabelledMark> LabelAll(PhotoMarks marks, IReadOnlyList<string> people)
    {
        var labelled = new List<LabelledMark>();
        var letter = 'A';
        foreach (var mark in marks.Marks)
        {
            if (mark.PersonAt is not { } at) labelled.Add(new LabelledMark(mark, $"{letter++}"));
            else if (at < people.Count) labelled.Add(new LabelledMark(mark, people[at]));
        }

        return labelled;
    }
}
