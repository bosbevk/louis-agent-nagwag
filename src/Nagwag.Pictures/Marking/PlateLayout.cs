using SkiaSharp;

namespace Nagwag.Pictures.Marking;

/// <summary>
/// Where every plate of one photo goes, off everybody's head. Each label always has its plate. More words join it only
/// where there is room beside its box, once all the labels have theirs.
/// </summary>
internal static class PlateLayout
{
    /// <summary>The plates of the note and of each box with a label.</summary>
    /// <param name="boxes">The boxes, the most important first.</param>
    /// <param name="note">Words for the whole picture, at its lower left; blank for none.</param>
    /// <param name="room">The size of the picture without its strip.</param>
    /// <param name="measure">How large a plate is with these lines on it.</param>
    public static IReadOnlyList<Plate> Arrange(IReadOnlyList<LabelledBox> boxes, string note, SKSizeI room,
        Func<IReadOnlyList<string>, SKSizeI> measure)
    {
        SKRectI[] people = [.. boxes.Where(marked => marked.IsPerson).Select(ToRect)];
        SKRectI[] heads = [.. people.Select(MayHoldHead)];
        SKRectI[] tops = [.. people.Select(UpperThird)];
        var plates = new List<Plate>();
        var owners = new List<LabelledBox?>();

        var lowerLeft = new SKRectI(0, room.Height, 0, room.Height);
        // The note comes first, so that no label covers it.
        if (!string.IsNullOrWhiteSpace(note)) Add(lowerLeft, note, null);
        foreach (var marked in boxes.Where(marked => !string.IsNullOrWhiteSpace(marked.Label)))
            Add(ToRect(marked), marked.Label, marked);

        // Everybody's fewer words come first, so nobody loses those to the longer line of somebody else.
        AddWords(marked => marked.FewerWords);
        AddWords(marked => marked.Words);
        return plates;

        void AddWords(Func<LabelledBox, string> wordsOf)
        {
            for (var at = 0; at < plates.Count; at++)
            {
                if (owners[at] is not { } marked || string.IsNullOrWhiteSpace(wordsOf(marked))) continue;

                string[] lines = [marked.Label, wordsOf(marked)];
                SKRectI[] taken = [.. plates.Where((_, other) => other != at).Select(plate => plate.Spot), .. people];
                if (PlateSpot.FindBeside(ToRect(marked), measure(lines), room, taken) is { } spot)
                    plates[at] = new Plate(spot, lines);
            }
        }

        void Add(SKRectI box, string words, LabelledBox? owner)
        {
            SKRectI[] taken = [.. plates.Select(plate => plate.Spot)];
            plates.Add(new Plate(PlateSpot.Find(box, measure([words]), room, taken, heads, tops), [words]));
            owners.Add(owner);
        }
    }

    /// <summary>The box in the drawing library's words.</summary>
    public static SKRectI ToRect(LabelledBox marked) =>
        new(marked.Box.Left, marked.Box.Top, marked.Box.Right, marked.Box.Bottom);

    /// <summary>
    /// Where somebody's head may be: in the upper third of a box that is higher than wide. In a wide one they may lie
    /// down with their head at either end, so there it is the whole box.
    /// </summary>
    private static SKRectI MayHoldHead(SKRectI box) => box.Width >= box.Height ? box : UpperThird(box);

    /// <summary>The upper third of a box.</summary>
    private static SKRectI UpperThird(SKRectI box) =>
        SKRectI.Create(box.Left, box.Top, box.Width, (int)Math.Ceiling(box.Height / 3.0));
}
