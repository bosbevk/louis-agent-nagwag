using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Spotter.RfDetr.Numbers;
using Nagwag.Spotter.RfDetr.Pieces;
using Nagwag.Spotter.RfDetr.Running;

namespace Nagwag.Spotter.RfDetr.Tests.Numbers;

/// <summary>The model's two outputs become finds in the whole view, or a fault, never a false empty answer.</summary>
public sealed class FoundNumbersTests
{
    private const int Person = 1;
    private const int Dog = 18;
    private const int Chair = 62;

    /// <summary>A piece's box is set back into the whole view.</summary>
    [Test]
    public void ABoxInAPiece_LandsRightInTheWholePhoto()
    {
        var outputs = new Outputs().Box(7, 0.5, 0.5, 0.3, 0.4).Score(7, Person, 0.9);
        var piece = LookPieces.ForTheProcessor.All[2];

        var find = Read(outputs, place: 2).Single();

        Assert.That(find.Box.Kind, Is.EqualTo(SpottedKind.Person));
        Assert.That(find.Box.Score, Is.EqualTo(0.9).Within(1e-6));
        Assert.That(find.Box.Area.Left, Is.EqualTo(piece.Left + (0.35 * piece.Width)).Within(1e-6));
        Assert.That(find.Box.Area.Width, Is.EqualTo(0.3 * piece.Width).Within(1e-6));
        Assert.That(find.Box.Area.Top, Is.EqualTo(0.3).Within(1e-6));
        Assert.That(find.Box.Area.Height, Is.EqualTo(0.4).Within(1e-6));
        Assert.That((find.Run, find.Place, find.IsCut, find.LeadsItsRow), Is.EqualTo((2, piece, false, true)));
    }

    /// <summary>Only a person or an animal is found, and only from the lowest score up.</summary>
    [Test]
    public void OnlyPeopleAndAnimals_AreFound_FromTheLowestScore()
    {
        var outputs = new Outputs()
            .Box(0, 0.5, 0.5, 0.2, 0.2).Score(0, Chair, 0.9)
            .Box(1, 0.5, 0.5, 0.2, 0.2).Score(1, Person, 0.1)
            .Box(2, 0.5, 0.5, 0.2, 0.2).Score(2, Dog, 0.6).Score(2, Person, 0.1);

        var find = Read(outputs).Single();

        Assert.That((find.Box.Kind, find.Box.Animal, find.LeadsItsRow),
            Is.EqualTo((SpottedKind.Animal, (AnimalKind?)AnimalKind.Dog, true)));
        Assert.That(find.Box.Score, Is.EqualTo(0.6).Within(1e-6));
    }

    /// <summary>
    /// Every kind of vehicle is kept apart from the finds, also under a chair's higher score, and neither an airplane
    /// nor a faint one is kept. None of them makes a look needed.
    /// </summary>
    [TestCase(2, 0.9, 1)]
    [TestCase(3, 0.9, 1)]
    [TestCase(4, 0.9, 1)]
    [TestCase(6, 0.9, 1)]
    [TestCase(8, 0.2, 1)]
    [TestCase(8, 0.1, 0)]
    [TestCase(5, 0.9, 0)]
    [TestCase(7, 0.9, 0)]
    public void AVehicle_IsKeptApartFromTheFinds(int number, double score, int expected)
    {
        var outputs = new Outputs().Box(0, 0.5, 0.5, 0.2, 0.2).Score(0, Chair, 0.95).Score(0, number, score);

        var found = ReadRun(outputs);

        Assert.That((found.Finds.Count, found.HasOneOutside, found.Vehicles.Count),
            Is.EqualTo((0, false, expected)));
        Assert.That(found.Vehicles.Select(box => (box.Kind, Math.Round(box.Area.Left, 3))),
            Is.All.EqualTo((SpottedKind.Vehicle, 0.4)));
    }

    /// <summary>A vehicle has the model's own word for it, that of its surest class. A person has none.</summary>
    [TestCase(2, "bicycle")]
    [TestCase(3, "car")]
    [TestCase(4, "motorcycle")]
    [TestCase(6, "bus")]
    [TestCase(8, "truck")]
    public void AVehicle_HasItsOwnName(int number, string name)
    {
        var outputs = new Outputs()
            .Box(0, 0.5, 0.5, 0.2, 0.2).Score(0, 3, 0.3).Score(0, 8, 0.3).Score(0, number, 0.9)
            .Box(1, 0.5, 0.5, 0.2, 0.2).Score(1, Person, 0.9);

        var found = ReadRun(outputs);

        Assert.That((found.Vehicles.Single().Name, found.Finds.Single().Box.Name), Is.EqualTo((name, "")));
    }

    /// <summary>A row an animal wins may still be a person, so the person's score is found too, as faint.</summary>
    [Test]
    public void APersonUnderAnAnimalsHigherScore_IsStillFound()
    {
        var outputs = new Outputs().Box(0, 0.5, 0.5, 0.2, 0.2).Score(0, Dog, 0.9).Score(0, Person, 0.5);

        var finds = Read(outputs).Select(find => (find.Box.Kind, find.LeadsItsRow));

        Assert.That(finds, Is.EquivalentTo(new[] { (SpottedKind.Animal, true), (SpottedKind.Person, false) }));
    }

    /// <summary>A person under a chair's higher score is found, and marked as not leading its row.</summary>
    [Test]
    public void APersonUnderAnotherClass_IsFound_ButDoesNotLead()
    {
        var outputs = new Outputs().Box(0, 0.5, 0.5, 0.2, 0.2).Score(0, Chair, 0.9).Score(0, Person, 0.5);

        Assert.That(Read(outputs).Single().LeadsItsRow, Is.False);
    }

    /// <summary>A side of a piece that cuts the photo is a cut edge; the photo's own side is none.</summary>
    [TestCase(0, 0.1, false)]
    [TestCase(1, 0.1, false)]
    [TestCase(1, 0.9, true)]
    [TestCase(1, 0.5, false)]
    [TestCase(2, 0.1, true)]
    [TestCase(2, 0.9, false)]
    public void ABoxAtAPiecesSide_IsCutOnlyWhereThePieceCutsThePhoto(int place, double middle, bool isCut)
    {
        var outputs = new Outputs().Box(0, middle, 0.5, 0.2, 0.2).Score(0, Person, 0.9);

        Assert.That(Read(outputs, place).Single().IsCut, Is.EqualTo(isCut));
    }

    /// <summary>
    /// With the narrowest edge a box near a side is whole, and the photo's own side, last piece too, still cuts nobody.
    /// </summary>
    [TestCase(2, 0.105, 0.01, true)]
    [TestCase(2, 0.105, 0, false)]
    [TestCase(2, 0.95, 0, false)]
    public void HowNearASideCounts_IsSaidByTheCaller(int place, double middle, double cutEdge, bool isCut)
    {
        var outputs = new Outputs().Box(0, middle, 0.5, 0.2, 0.2).Score(0, Person, 0.9);

        Assert.That(Read(outputs, place, cutEdge).Single().IsCut, Is.EqualTo(isCut));
    }

    /// <summary>One number that isn't finite spoils the run, wherever it stands.</summary>
    [TestCase(float.NaN, true)]
    [TestCase(float.PositiveInfinity, false)]
    public void ANumberThatIsntFinite_IsAFault(float number, bool inTheBoxes)
    {
        var outputs = new Outputs();
        (inTheBoxes ? outputs.Dets : outputs.Labels)[^1] = number;

        Assert.That(() => Read(outputs), Throws.TypeOf<InvalidDataException>());
    }

    /// <summary>Fewer rows, other widths or two photos at once are a fault, not an empty answer.</summary>
    [TestCase(1, 299, 4, 91)]
    [TestCase(1, 300, 5, 91)]
    [TestCase(1, 300, 4, 80)]
    [TestCase(2, 300, 4, 91)]
    public void AnotherShape_IsAFault_NotAnEmptyAnswer(int photos, int rows, int sides, int classes)
    {
        var dets = new TensorValues([photos, rows, sides], new float[photos * rows * sides]);
        var labels = new TensorValues([photos, rows, classes], new float[photos * rows * classes]);

        Assert.That(
            () => FoundNumbers.Read(dets, labels, LookPieces.ForTheProcessor.All[0], 0, 0.15, 0.01),
            Throws.TypeOf<InvalidDataException>());
    }

    /// <summary>A box outside the view costs only its own row, and is told of. The others are still found.</summary>
    [TestCase(-0.5, 0.5)]
    [TestCase(1.5, 0.5)]
    [TestCase(0.5, -0.5)]
    [TestCase(0.5, 1.5)]
    public void ABoxOutsideTheView_IsSkippedAndSaid(double middleX, double middleY)
    {
        var outputs = new Outputs()
            .Box(0, middleX, middleY, 0.2, 0.2).Score(0, Person, 0.9)
            .Box(1, 0.5, 0.5, 0.2, 0.2).Score(1, Person, 0.8);

        var found = ReadRun(outputs);

        Assert.That(found.Finds.Single().Box.Score, Is.EqualTo(0.8).Within(1e-6));
        Assert.That(found.HasOneOutside, Is.True);
    }

    /// <summary>A box outside the view that scores next to nothing is nobody, and is not told of.</summary>
    [Test]
    public void ABoxOutsideTheView_ThatScoresNothing_IsNotSaid() =>
        Assert.That(ReadRun(new Outputs().Box(0, 1.5, 0.5, 0.2, 0.2)).HasOneOutside, Is.False);

    /// <summary>A box outside its piece and in the view is an ordinary find.</summary>
    [Test]
    public void ABoxOutsideItsPiece_ButInTheView_IsFound()
    {
        var found = ReadRun(new Outputs().Box(0, 1.5, 0.5, 0.2, 0.2).Score(0, Person, 0.9), place: 1);

        Assert.That((found.Finds.Count, found.HasOneOutside), Is.EqualTo((1, false)));
    }

    /// <summary>What a run on the place of this number found in the view, from a score of 0.15.</summary>
    private static IReadOnlyList<RawFind> Read(Outputs outputs, int place = 0, double cutEdge = 0.01) =>
        ReadRun(outputs, place, cutEdge).Finds;

    /// <summary>All a run on the place of this number gave.</summary>
    private static FoundInRun ReadRun(Outputs outputs, int place = 0, double cutEdge = 0.01) =>
        FoundNumbers.Read(outputs.DetsValues, outputs.LabelsValues, LookPieces.ForTheProcessor.All[place], place, 0.15,
            cutEdge);
}
