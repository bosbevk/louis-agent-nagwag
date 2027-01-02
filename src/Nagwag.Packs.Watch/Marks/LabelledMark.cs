using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Marks.Telling;
using Nagwag.Packs.Watch.Messages.Marks;
using Nagwag.Packs.Watch.Messages.Marks.Holes;
using Nagwag.Packs.Watch.Messages.Marks.Holes.Labels;
using Nagwag.Pictures.Cutting;
using Nagwag.Pictures.Marking;

namespace Nagwag.Packs.Watch.Marks;

/// <summary>A mark with the words that stand beside it on the photo.</summary>
/// <param name="Mark">The mark.</param>
/// <param name="Label">A person's name from the chat, or a letter for anything else.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record LabelledMark(PhotoMark Mark, string Label)
{
    /// <summary>
    /// What somebody wears and how they hold themselves, under their name; empty when neither is known, and for a
    /// thing.
    /// </summary>
    public string Words { get; init; } = "";

    /// <summary>What stands there instead where that has no room: what they wear alone.</summary>
    public string FewerWords { get; init; } = "";

    /// <summary>
    /// What the chat calls it, where its plate has that and no number or letter; blank where it has those.
    /// </summary>
    public string Called { get; init; } = "";

    /// <summary>What somebody wears, such as "red jacket"; empty when that isn't known.</summary>
    public string Clothing => Called == MarkKind.Person.Wire() ? "" : Called.Length > 0 ? Called : FewerWords;

    /// <summary>What stands first on its plate: somebody's name, or what a thing is with its letter.</summary>
    public string Title
    {
        get
        {
            if (Called.Length > 0) return Called;
            if (Mark.PersonAt is not null) return Label;

            var title = new TitleHoles(ThingNames.NameOf(Mark), Label);
            return MessageText.Format(MarkMessage.Title, title);
        }
    }

    /// <summary>
    /// Labels the marks of one photo: each person by their name, and everything else from A on. A person's mark whose
    /// name isn't among these is left out.
    /// </summary>
    /// <param name="marks">The photo's marks.</param>
    /// <param name="people">Each listed person's name, in the order of the reading's list.</param>
    /// <param name="plates">What stands under each name, in the same order; none when nobody asked.</param>
    public static IReadOnlyList<LabelledMark> LabelAll(PhotoMarks marks, IReadOnlyList<string> people,
        IReadOnlyList<PlateWords>? plates = null)
    {
        var labelled = new List<LabelledMark>();
        var letter = 'A';
        foreach (var mark in marks.Marks)
        {
            if (mark.PersonAt is not { } at) labelled.Add(new LabelledMark(mark, $"{letter++}"));
            else if (at < people.Count) labelled.Add(Name(mark, people[at], plates?.ElementAtOrDefault(at)));
        }

        return labelled;
    }

    /// <summary>
    /// The same for the person finder's boxes. Somebody's plate has what they wear, or that it is a person, and a
    /// thing's only its short name. Their labels are only for the AI that asks for a closer look, each one its own.
    /// </summary>
    public static IReadOnlyList<LabelledMark> LabelFound(PhotoMarks marks, IReadOnlyList<string> people,
        IReadOnlyList<PlateWords>? plates = null)
    {
        var times = new Dictionary<string, int>();
        return [.. marks.Marks.Where(mark => mark.PersonAt is null || mark.PersonAt < people.Count).Select(Label)];

        LabelledMark Label(PhotoMark mark)
        {
            if (mark.PersonAt is not { } at) return new LabelledMark(mark, Tell(mark)) { Called = mark.Name };

            var plate = plates?.ElementAtOrDefault(at);
            return new LabelledMark(mark, people[at])
            {
                Called = plate?.Clothing is { Length: > 0 } worn ? worn : MarkKind.Person.Wire(),
                Words = plate?.Posture ?? ""
            };
        }

        // Two cars are "car" and "car (2)", or the closer look would always take the first.
        string Tell(PhotoMark mark)
        {
            var name = mark.Kind.IsPerson() ? MessageText.Format(MarkMessage.UnnamedPerson) : mark.Name;
            var number = times[name] = times.GetValueOrDefault(name) + 1;
            var another = new AnotherHoles(name, number);
            return number == 1 ? name : MessageText.Format(MarkMessage.Another, another);
        }
    }

    /// <summary>This mark as it is drawn round that box.</summary>
    public LabelledBox DrawnAt(PictureBox box) => new(box, Title)
    {
        Words = Words,
        FewerWords = FewerWords,
        IsPerson = Mark.Kind.IsPerson() || MarkKinds.IsPersonsName(Mark.Name)
    };

    /// <summary>The mark of somebody by this name, with what is known of them.</summary>
    private static LabelledMark Name(PhotoMark mark, string name, PlateWords? plate) => new(mark, name)
    {
        Words = plate?.TellAll() ?? "",
        FewerWords = plate?.Clothing ?? ""
    };
}
