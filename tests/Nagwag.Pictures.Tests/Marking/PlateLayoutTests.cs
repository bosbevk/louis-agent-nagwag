using Nagwag.Pictures.Cutting;
using Nagwag.Pictures.Marking;
using SkiaSharp;

namespace Nagwag.Pictures.Tests.Marking;

/// <summary>
/// Every plate of a photo together: each name has one, more words come only where there is room, and none lies over
/// anybody's head.
/// </summary>
public sealed class PlateLayoutTests
{
    private const string Note = "Pointers, not proof.";

    private static readonly SKSizeI Room = new(1000, 600);

    /// <summary>The name stands first and the words under it, on one plate above the box.</summary>
    [Test]
    public void TheWords_StandUnderTheName()
    {
        var plate = Arrange("", Person("200,200,300,500")).Single();

        Assert.That((plate.Spot, string.Join(" / ", plate.Lines)),
            Is.EqualTo((SKRectI.Create(200, 160, 100, 40), "man 1 / blue shirt")));
    }

    /// <summary>Somebody as high as the photo has their words at their side.</summary>
    [Test]
    public void WithNoRoomAbove_TheWordsStandAtTheSide()
    {
        var plate = Arrange("", Person("400,0,600,600")).Single();

        Assert.That((plate.Lines.Count, plate.Spot), Is.EqualTo((2, SKRectI.Create(600, 0, 100, 40))));
    }

    /// <summary>
    /// No plate lies over a head: not the name of somebody at the photo's upper edge, of a neighbour, of whom lies
    /// down, or of a thing, and not the note either.
    /// </summary>
    [TestCase("400,0,600,600")]
    [TestCase("20,0,980,600")]
    [TestCase("300,0,500,600 500,0,700,600 100,0,300,600")]
    [TestCase("300,100,500,500 310,320,480,590")]
    [TestCase("0,480,400,600")]
    [TestCase("0,540,30,600 400,10,440,590 thing:405,40,435,70")]
    public void NoPlate_LiesOverAHead(string boxes)
    {
        var marked = boxes.Split(' ')
            .Select(box => box.StartsWith("thing:", StringComparison.Ordinal)
                ? Person(box[6..]) with { Label = "dog A", IsPerson = false, Words = "" }
                : Person(box)).ToArray();

        var plates = Arrange(Note, marked);

        var heads = marked.Where(box => box.IsPerson).Select(box => box.Box)
            .Select(box => new SKRectI(box.Left, box.Top, box.Right, box.Top + (box.Bottom - box.Top) / 3)).ToList();
        Assert.That(plates, Has.Count.EqualTo(marked.Length + 1));
        Assert.That(plates.Where(plate => heads.Any(plate.Spot.IntersectsWith)), Is.Empty);
        Assert.That(plates.Select((one, at) => plates.Skip(at + 1).Any(other => one.Spot.IntersectsWith(other.Spot))),
            Has.All.False);
    }

    /// <summary>Whoever lies down may have their head at either end, so nothing stands over them at all.</summary>
    [Test]
    public void SomebodyLyingDown_HasNoPlateOverThem()
    {
        var lying = Person("0,480,400,600");

        var plates = Arrange(Note, lying);

        Assert.That(plates.Any(plate => plate.Spot.IntersectsWith(new SKRectI(0, 480, 400, 600))), Is.False);
    }

    /// <summary>
    /// Where the words are too wide for the room beside somebody, the fewer ones stand there, and the name alone where
    /// those are too wide as well.
    /// </summary>
    [TestCase(190, "man 1 / blue shirt, sitting")]
    [TestCase(180, "man 1 / blue shirt")]
    [TestCase(100, "man 1 / blue shirt")]
    [TestCase(90, "man 1")]
    public void WithLittleRoom_FewerWordsStand(int room, string lines)
    {
        var somebody = Person($"0,0,{1000 - room},600") with
        {
            Words = "blue shirt, sitting",
            FewerWords = "blue shirt"
        };

        var plate = Arrange("", somebody).Single();

        Assert.That(string.Join(" / ", plate.Lines), Is.EqualTo(lines));
    }

    /// <summary>Between two people with little room, both have their fewer words, and neither has more.</summary>
    [Test]
    public void TheWordsOfOne_NeverCostAnotherTheirFewerOnes()
    {
        LabelledBox[] people =
        [
            .. new[] { "0,0,400,600", "600,0,1000,600" }.Select(box => Person(box) with
            {
                Words = "blue shirt, sitting",
                FewerWords = "blue shirt"
            })
        ];

        var plates = Arrange("", people);

        Assert.That(plates.Select(plate => string.Join(" / ", plate.Lines)), Has.All.EqualTo("man 1 / blue shirt"));
    }

    /// <summary>
    /// Where there is no room beside somebody that is off everybody, the name stands alone. Every name is there, also
    /// when the words of the first would have taken the only place for the second.
    /// </summary>
    [TestCase("20,0,980,600")]
    [TestCase("0,0,250,600 250,0,500,600 500,0,750,600 750,0,1000,600")]
    public void WithNoRoom_OnlyTheNameStands(string boxes)
    {
        var people = boxes.Split(' ').Select(Person).ToArray();

        var plates = Arrange("", people);

        Assert.That(plates.Select(plate => string.Join(" / ", plate.Lines)), Is.EqualTo(people.Select(_ => "man 1")));
    }

    /// <summary>When heads leave no place at all, the name is still there.</summary>
    [Test]
    public void WhenHeadsLeaveNoPlace_TheNameStillStands()
    {
        LabelledBox[] people = [Person("0,0,1000,600"), Person("0,200,1000,600"), Person("0,400,1000,600")];

        Assert.That(Arrange("", people), Has.Count.EqualTo(3));
    }

    /// <summary>Somebody in a blue shirt, in the box with these four edges.</summary>
    private static LabelledBox Person(string box)
    {
        var edges = box.Split(',').Select(int.Parse).ToArray();
        return new LabelledBox(new PictureBox(edges[0], edges[1], edges[2], edges[3]), "man 1")
        {
            Words = "blue shirt",
            IsPerson = true
        };
    }

    /// <summary>The plates, where a letter is 10 wide and a line 20 high.</summary>
    private static IReadOnlyList<Plate> Arrange(string note, params LabelledBox[] boxes) => PlateLayout.Arrange(boxes,
        note, Room, lines => new SKSizeI(10 * lines.Max(line => line.Length), 20 * lines.Count));
}
