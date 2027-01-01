using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Spotter.RfDetr.Numbers;
using Nagwag.Spotter.RfDetr.Pieces;
using Nagwag.Spotter.RfDetr.Tests.Numbers;
using Nagwag.Spotter.RfDetr.Things;

namespace Nagwag.Spotter.RfDetr.Tests.Things;

/// <summary>The things come out of the same outputs as the people, each once, and change nothing of those.</summary>
public sealed class FoundThingsTests
{
    private const int Person = 1;
    private const int Car = 3;
    private const int Truck = 8;
    private const int Boat = 9;
    private const int Dog = 18;
    private const int Backpack = 27;
    private const int Knife = 49;
    private const int Chair = 62;

    /// <summary>Every kind is known by the maker's number for it.</summary>
    [TestCase(2, ThingKind.Bicycle)]
    [TestCase(3, ThingKind.Car)]
    [TestCase(4, ThingKind.Motorcycle)]
    [TestCase(6, ThingKind.Bus)]
    [TestCase(8, ThingKind.Truck)]
    [TestCase(15, ThingKind.Bench)]
    [TestCase(27, ThingKind.Backpack)]
    [TestCase(28, ThingKind.Umbrella)]
    [TestCase(31, ThingKind.Handbag)]
    [TestCase(33, ThingKind.Suitcase)]
    [TestCase(39, ThingKind.BaseballBat)]
    [TestCase(44, ThingKind.Bottle)]
    [TestCase(49, ThingKind.Knife)]
    [TestCase(62, ThingKind.Chair)]
    [TestCase(64, ThingKind.PottedPlant)]
    [TestCase(72, ThingKind.Tv)]
    [TestCase(73, ThingKind.Laptop)]
    [TestCase(77, ThingKind.CellPhone)]
    public void EachKind_HasItsNumber(int number, ThingKind kind)
    {
        var outputs = new Outputs().Box(0, 0.5, 0.5, 0.2, 0.2).Score(0, number, 0.9);

        var thing = Find(outputs, SomebodyInTheMiddle()).Single();

        Assert.That(thing.Kind, Is.EqualTo(kind));
        Assert.That((thing.Score, thing.Area.Left, thing.Area.Width),
            Is.EqualTo((0.9, 0.4, 0.2)).Within(1e-6));
    }

    /// <summary>Somebody, an animal, a boat and a thing it isn't sure enough of are no things.</summary>
    [TestCase(Person, 0.9)]
    [TestCase(Dog, 0.9)]
    [TestCase(Boat, 0.9)]
    [TestCase(Backpack, 0.49)]
    public void WhatIsNoThing_IsLeftOut(int number, double score) =>
        Assert.That(Find(new Outputs().Box(0, 0.5, 0.5, 0.2, 0.2).Score(0, number, score)), Is.Empty);

    /// <summary>A kind a person switched off isn't told of, and not as the next likeliest kind either.</summary>
    [Test]
    public void AKindSwitchedOff_IsNotToldOf_ByAnotherNameEither()
    {
        var outputs = new Outputs()
            .Box(0, 0.2, 0.5, 0.2, 0.2).Score(0, Car, 0.9).Score(0, Truck, 0.6)
            .Box(1, 0.8, 0.5, 0.2, 0.2).Score(1, Truck, 0.7);

        var things = Find(outputs, limits: new ThingLimits(kinds: [ThingKind.Truck]));

        Assert.That(things.Select(one => Math.Round(one.Area.Left, 3)), Is.EqualTo(new[] { 0.7 }));
        Assert.That(Find(outputs, limits: new ThingLimits(kinds: [])), Is.Empty);
    }

    /// <summary>A lower score lets more through, and one outside its range is refused.</summary>
    [Test]
    public void TheScore_IsSetWithinItsRange()
    {
        var faint = new Outputs().Box(0, 0.5, 0.5, 0.2, 0.2).Score(0, Chair, 0.35);

        Assert.That(Find(faint, limits: new ThingLimits(score: 0.3)), Has.Count.EqualTo(1));
        Assert.That(() => new ThingLimits(score: 0.29), Throws.TypeOf<ArgumentOutOfRangeException>());
        Assert.That(() => new ThingLimits(score: 0.91), Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    /// <summary>
    /// Two of one kind that share half are one, the surest. A car and a truck in one place are one vehicle too, and two
    /// chairs side by side stay two.
    /// </summary>
    [TestCase(Chair, 0.52, Chair, 1)]
    [TestCase(Chair, 0.70, Chair, 2)]
    [TestCase(Car, 0.52, Truck, 1)]
    [TestCase(Chair, 0.52, Backpack, 2)]
    public void OneThingSeenTwice_IsOne(int one, double middle, int other, int expected)
    {
        var things = Find(new Outputs()
            .Box(0, 0.50, 0.5, 0.2, 0.2).Score(0, one, 0.9)
            .Box(1, middle, 0.5, 0.2, 0.2).Score(1, other, 0.8));

        Assert.That(things, Has.Count.EqualTo(expected));
        Assert.That(things[0].Score, Is.EqualTo(0.9).Within(1e-6));
    }

    /// <summary>What a piece's side cut off goes for the whole one of another run, however sure it is.</summary>
    [Test]
    public void AThingCutByAPiece_GoesForTheWholeOne()
    {
        var found = new FoundThings(new ThingLimits(), new JoinLimits());
        // A car from 0.25 to 0.75 of the view, of which the piece that ends at 0.7 sees the most, cut at both sides.
        Add(found, new Outputs().Box(0, 0.5, 0.5, 0.5, 0.3).Score(0, Car, 0.6), place: 0);
        Add(found, new Outputs().Box(0, 0.5, 0.5, 1.0, 0.3).Score(0, Car, 0.9), place: 2);

        var things = found.Join([]);

        Assert.That(things.Select(one => Math.Round(one.Area.Width, 3)), Is.EqualTo(new[] { 0.5 }));
    }

    /// <summary>A knife is told of only near a person. Near a dog or alone it is likely something else.</summary>
    [TestCase(SpottedKind.Person, 0.5, 1)]
    [TestCase(SpottedKind.Person, 0.05, 0)]
    [TestCase(SpottedKind.Animal, 0.5, 0)]
    public void AKnife_IsToldOf_OnlyNearAPerson(SpottedKind kind, double left, int expected)
    {
        var knife = new Outputs().Box(0, 0.6, 0.5, 0.05, 0.05).Score(0, Knife, 0.8);

        Assert.That(Find(knife, [new SpottedBox(kind, new ViewArea(left, 0.3, 0.1, 0.3), 0.9)]),
            Has.Count.EqualTo(expected));
    }

    /// <summary>One wholly outside the view has no place to tell of.</summary>
    [Test]
    public void AThingOutsideTheView_IsLeftOut() =>
        Assert.That(Find(new Outputs().Box(0, 1.5, 0.5, 0.2, 0.2).Score(0, Chair, 0.9)), Is.Empty);

    /// <summary>A thing that scores above an animal or a person in their row changes nothing of them.</summary>
    [TestCase(Dog)]
    [TestCase(Person)]
    public void AThingAboveSomebody_ChangesNothingOfThem(int number)
    {
        var found = Read(new Outputs().Box(0, 0.5, 0.5, 0.2, 0.2).Score(0, number, 0.6).Score(0, Boat, 0.9));
        var withThing = Read(new Outputs().Box(0, 0.5, 0.5, 0.2, 0.2).Score(0, number, 0.6).Score(0, Chair, 0.9));

        Assert.That(withThing.Finds, Is.EqualTo(found.Finds));
        Assert.That(withThing.HasOneOutside, Is.EqualTo(found.HasOneOutside));
    }

    private static FoundInRun Read(Outputs outputs) =>
        FoundNumbers.Read(outputs.DetsValues, outputs.LabelsValues, LookPieces.ForTheProcessor.All[0], 0, 0.15, 0.01);

    private static IReadOnlyList<SpottedBox> SomebodyInTheMiddle() =>
        [new SpottedBox(SpottedKind.Person, new ViewArea(0.4, 0.3, 0.1, 0.4), 0.9)];

    /// <summary>The things one run of the whole view finds beside these boxes.</summary>
    private static IReadOnlyList<SpottedThing> Find(Outputs outputs, IReadOnlyList<SpottedBox>? boxes = null,
        ThingLimits? limits = null)
    {
        var found = new FoundThings(limits ?? new ThingLimits(), new JoinLimits());
        Add(found, outputs, place: 0);
        return found.Join(boxes ?? []);
    }

    private static void Add(FoundThings found, Outputs outputs, int place) =>
        found.Add(outputs.DetsValues, outputs.LabelsValues, LookPieces.ForTheProcessor.All[place], place);
}
