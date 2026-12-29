using Nagwag.Packs.Watch.Reading.First;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Changes;
using static Nagwag.Packs.Watch.Tests.Spotting.Changes.SceneRig;

namespace Nagwag.Packs.Watch.Tests.Spotting.Changes;

/// <summary>What a person reads as people and animals come, go and move, photo by photo.</summary>
public sealed class SeenChangesTests
{
    private const string OnTheLeft = "I see a person on the left.";
    private const string NoneSeen = "I don't see them in the picture any more. They may still be there.";

    private SceneRig _rig = new();

    /// <summary>A scene nobody has looked at yet.</summary>
    [SetUp]
    public void StartAnew() => _rig = new SceneRig();

    /// <summary>A person whose box is sure enough is said on that same photo, and only once.</summary>
    [TestCase(0.1, "I see a person on the left.")]
    [TestCase(0.5, "I see a person in the middle.")]
    [TestCase(0.98, "I see a person on the right.", TestName = "SomebodyCutOffAtTheEdge_CameAtOnce")]
    public void APersonOnOnePhoto_CameAtOnce(double middle, string line)
    {
        Assert.That(_rig.Photo(Person(middle, score: 0.5)), Is.EqualTo(new[] { line }));
        Assert.That(_rig.Photo(Person(middle, score: 0.5)), Is.Empty);
    }

    /// <summary>A weak box waits for a second photo, but whoever decides to look hears of it at once.</summary>
    [Test]
    public void AWeakBox_WaitsForASecondPhoto()
    {
        Assert.That(_rig.Photo(Person(0.2, score: 0.4)), Is.Empty);
        Assert.That(_rig.Last.InView, Has.Count.EqualTo(1));
        Assert.That(_rig.Photo(Person(0.2, score: 0.4)), Is.EqualTo(new[] { OnTheLeft }));
    }

    /// <summary>An animal is said too, and beside it a person is no second one.</summary>
    [Test]
    public void AnAnimal_IsSaid_BesideAPerson()
    {
        Assert.That(_rig.Photo(Animal(0.1)), Is.EqualTo(new[] { "I see an animal on the left." }));
        Assert.That(_rig.Photo(Animal(0.1), Person(0.8)), Is.EqualTo(new[] { "I see a person on the right." }));
    }

    /// <summary>One beside another is said at once when the box is sure and clear, else on the next photo.</summary>
    [TestCase(0.8, 0.9, 1, "Another person is on the right. I see two people now.")]
    [TestCase(0.8, 0.4, 2, "Another person is on the right. I see two people now.")]
    [TestCase(0.26, 0.9, 2, "Another person is on the left. I see two people now.",
        TestName = "OneBehindAnother_Waits")]
    public void OneBesideAnother_IsSaid(double middle, double score, int onPhoto, string line)
    {
        _rig.Photo(Person(0.2));

        for (var photo = 1; photo <= 3; photo++)
            Assert.That(_rig.Photo(Person(0.2), Person(middle, score: score)),
                photo == onPhoto ? Is.EqualTo(new[] { line }) : Is.Empty, $"photo {photo}");
    }

    /// <summary>A box that is there for one photo only, weak and beside somebody, gives no line.</summary>
    [Test]
    public void AWeakBoxOnOnePhoto_GivesNoLine()
    {
        _rig.Photo(Person(0.2));
        _rig.Photo(Person(0.2), Person(0.8, score: 0.4));
        _rig.Photos(5, Person(0.2));

        Assert.That(_rig.Said, Has.Count.EqualTo(1));
    }

    /// <summary>More than one new person on a photo is one line, with their number as a word up to five.</summary>
    [TestCase(2, "I see two people now.")]
    [TestCase(6, "I see 6 people now.")]
    public void SomeAtOnce_AreOneLine(int people, string line) =>
        Assert.That(_rig.Photo([.. Enumerable.Range(0, people).Select(at => Person(0.1 + at * 0.15))]),
            Is.EqualTo(new[] { line }));

    /// <summary>One missed on a single photo is no change.</summary>
    [Test]
    public void OneLostPhoto_IsNoChange()
    {
        _rig.Photo(Person(0.2), Person(0.8));

        Assert.That(_rig.Photo(Person(0.2)), Is.Empty);
        Assert.That(_rig.Photo(Person(0.2), Person(0.8)), Is.Empty);
        Assert.That(_rig.Photo(), Is.Empty);
        Assert.That(_rig.Photo(Person(0.2), Person(0.8)), Is.Empty);
    }

    /// <summary>After two photos without one of them it says how many it sees.</summary>
    [Test]
    public void TwoLostPhotos_AndOneIsLeft()
    {
        _rig.Photo(Person(0.2), Person(0.8));

        Assert.That(_rig.Photo(Person(0.2)), Is.Empty);
        Assert.That(_rig.Photo(Person(0.2)), Is.EqualTo(new[] { "I see one person now." }));
    }

    /// <summary>The last one out of the picture is said once, and as somebody who may still be there.</summary>
    [Test]
    public void TheLastOneGone_IsNeverToldAsNobodyThere()
    {
        _rig.Photo(Person(0.2), Person(0.8));

        Assert.That(_rig.Photo(), Is.Empty);
        Assert.That(_rig.Photo(), Is.EqualTo(new[] { NoneSeen }));
        Assert.That(_rig.Photo(), Is.Empty);
        Assert.That(_rig.Photo(Person(0.2)), Is.EqualTo(new[] { OnTheLeft }));
    }

    /// <summary>
    /// A photo the spotter couldn't look at changes nothing, and counts for nothing: one without somebody before it
    /// and one after it are two.
    /// </summary>
    [Test]
    public void ANotSpotted_ChangesNothing([Values] SpotterFailure why)
    {
        _rig.Photo(Person(0.2));
        _rig.Photo();
        for (var photo = 0; photo < 5; photo++) Assert.That(_rig.NoLook(why), Is.Empty);
        Assert.That(_rig.Last.InView, Has.Count.EqualTo(1));

        Assert.That(_rig.Photo(), Is.EqualTo(new[] { NoneSeen }));
    }

    /// <summary>
    /// Where a box came and went twice, the next one needs two photos and a better score. It is only that place, and
    /// only for ten minutes.
    /// </summary>
    [Test]
    public void AWaveringPlace_NeedsTwo()
    {
        for (var time = 0; time < 2; time++)
        {
            _rig.Photo(Person(0.2, score: 0.5));
            _rig.Photos(2);
        }

        _rig.Photos(5, Person(0.2, score: 0.55));
        Assert.That(_rig.Said, Has.Count.EqualTo(4), "a box no better than before");
        _rig.Photos(2);
        Assert.That(_rig.Photo(Person(0.2)), Is.Empty);
        Assert.That(_rig.Photo(Person(0.2)), Is.EqualTo(new[] { OnTheLeft }));
        Assert.That(_rig.Photo(Person(0.2), Person(0.8)), Has.Length.EqualTo(1), "another place");

        _rig.Photos(2);
        _rig.Pause(TimeSpan.FromMinutes(11));
        Assert.That(_rig.Photo(Person(0.2, score: 0.5)), Is.EqualTo(new[] { OnTheLeft }));
    }

    /// <summary>Whoever is seen after a pause with no photos is a new one, not the one of before who moved.</summary>
    [Test]
    public void SomebodyAfterAPause_IsNew()
    {
        _rig.Photo(Person(0.2));
        _rig.Pause(TimeSpan.FromMinutes(5));

        Assert.That(_rig.Photo(Person(0.8)), Is.EqualTo(new[] { "I see a person on the right." }));
    }

    /// <summary>A walk is said on the first photo in each new part of the picture, also with long steps.</summary>
    [Test]
    public void AWalk_IsSaidOnceForEachPart()
    {
        foreach (var middle in new[] { 0.15, 0.25, 0.5, 0.55, 0.95, 0.9, 0.1 }) _rig.Photo(Person(middle));

        Assert.That(_rig.Said, Is.EqualTo(new[]
        {
            OnTheLeft, "The person went from the left to the middle.",
            "The person went from the middle to the right.", "The person went from the right to the left."
        }));
    }

    /// <summary>With two in the picture, the line doesn't sound as if there is only one.</summary>
    [Test]
    public void OneOfTwoWhoMoves_IsAPerson()
    {
        _rig.Photo(Person(0.2), Person(0.9));

        Assert.That(_rig.Photo(Person(0.5), Person(0.9)),
            Is.EqualTo(new[] { "A person went from the left to the middle." }));
    }

    /// <summary>Somebody who stands on the line between two parts isn't said to go to and fro.</summary>
    [Test]
    public void StandingOnTheLine_IsNoMove()
    {
        for (var photo = 0; photo < 10; photo++) _rig.Photos(2, Person(photo % 2 == 0 ? 0.32 : 0.37));

        Assert.That(_rig.Said, Has.Count.EqualTo(1));
    }

    /// <summary>Two who cross, one hidden behind the other on a photo, stay two and nobody is new.</summary>
    [Test]
    public void TwoWhoCross_StayTwo()
    {
        _rig.Photo(Person(0.2), Person(0.8));
        _rig.Photo(Person(0.42), Person(0.58));
        _rig.Photo(Person(0.5));
        _rig.Photo(Person(0.42), Person(0.58));
        _rig.Photos(3, Person(0.2), Person(0.8));

        Assert.That(_rig.Said.Where(line => !line.Contains(" went ")), Is.EqualTo(new[] { "I see two people now." }));
    }

    /// <summary>Two boxes on one person, nearly the same, are one person.</summary>
    [Test]
    public void TwoBoxesOnOnePerson_AreOne()
    {
        _rig.Photos(5, Person(0.5, width: 0.2), Person(0.51, width: 0.2, score: 0.6));

        Assert.That(_rig.Said, Is.EqualTo(new[] { "I see a person in the middle." }));
    }

    /// <summary>A person who holds a dog up: the person is said at once, and the dog on the next photo.</summary>
    [Test]
    public void ADogThatIsHeldUp_IsSaidBesideItsPerson()
    {
        var dog = SpottedBox.FromEdges(SpottedKind.Animal, 0.42, 0.3, 0.58, 0.6, 0.9);

        Assert.That(_rig.Photo(dog, Person(0.5, width: 0.2)), Is.EqualTo(new[] { "I see a person in the middle." }));
        Assert.That(_rig.Photo(dog, Person(0.5, width: 0.2)), Is.EqualTo(new[] { "I see an animal in the middle." }));
        _rig.Photos(3, dog, Person(0.5, width: 0.2));
        Assert.That(_rig.Said, Has.Count.EqualTo(2));
    }

    /// <summary>
    /// What never moves gives one line, also after a pause. It stays in view for whoever decides to look, since it may
    /// be somebody who sits still.
    /// </summary>
    [Test]
    public void WhatNeverMoves_GivesOneLine_AndStaysInView()
    {
        _rig.Photos(30, Person(0.5));
        _rig.Pause(TimeSpan.FromHours(1));
        _rig.Photos(3, Person(0.5));

        Assert.That(_rig.Said, Has.Count.EqualTo(1));
        Assert.That(_rig.Last.InView, Is.EqualTo(new[]
        {
            new SeenThing(SpottedKind.Person, Person(0.5).Area, FirstPlace.Middle, NeverMoved: true)
        }));
    }

    /// <summary>Somebody who comes beside what never moves, or stands in front of it, is said at once.</summary>
    [TestCase(0.8, true, "Another person is on the right. I see two people now.")]
    [TestCase(0.55, false, "I see a person in the middle.")]
    public void SomebodyByWhatNeverMoves_IsSaid(double middle, bool isStillSeen, string line)
    {
        var shelf = SpottedBox.FromEdges(SpottedKind.Person, 0.5, 0.3, 0.54, 0.36, 0.5);
        _rig.Photos(15, shelf);

        SpottedBox[] boxes = isStillSeen ? [shelf, Person(middle)] : [Person(middle, width: 0.2)];
        Assert.That(_rig.Photo(boxes), Is.EqualTo(new[] { line }));
    }

    /// <summary>Somebody who sat still and gets up is said to go, and no longer counts as still.</summary>
    [Test]
    public void OneWhoSatStillAndGetsUp_IsSaidToGo()
    {
        _rig.Photos(15, Person(0.2, width: 0.2));
        foreach (var middle in new[] { 0.28, 0.5 }) _rig.Photo(Person(middle, width: 0.2));

        Assert.That(_rig.Said, Is.EqualTo(new[] { OnTheLeft, "The person went from the left to the middle." }));
        Assert.That(_rig.Last.InView[0].NeverMoved, Is.False);
    }

    /// <summary>An answer for an older photo than the last changes nothing.</summary>
    [Test]
    public void AnOlderPhoto_NeverTakesSomebodyAway()
    {
        _rig.Photos(2, Person(0.2));

        for (var time = 0; time < 3; time++) Assert.That(_rig.Late(), Is.Empty);
        Assert.That(_rig.Last.InView, Has.Count.EqualTo(1));
    }
}
