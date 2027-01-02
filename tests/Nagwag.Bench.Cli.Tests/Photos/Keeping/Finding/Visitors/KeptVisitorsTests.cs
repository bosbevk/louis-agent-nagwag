using Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;
using Nagwag.Packs.Watch.Movements.Keeping.Finding;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Pictures;

namespace Nagwag.Bench.Cli.Tests.Photos.Keeping.Finding.Visitors;

/// <summary>
/// "Show me all pics with the woman in the blue top", of a visitor who was read as a woman on two photos and only as a
/// person on the rest: all photos of that one visitor are found, and none of anybody else.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class KeptVisitorsTests : IDisposable
{
    private readonly WrittenEvents _written = new();

    /// <summary>The visit as it was read, and then a man in an orange jacket.</summary>
    public KeptVisitorsTests() => _written.PlantVisit("21-00-00",
        (0, [Read("person 1", "person", "blue", "shirt")]), (5, [Read("person 1", "woman", "blue", "shirt")]),
        (10, [Read("person 1", "person", "blue", "shirt")]), (15, [Read("person 1", "woman", "blue", "dress")]),
        (20, []), (25, [Read("man 2", "man", "orange", "jacket")]));

    /// <inheritdoc />
    public void Dispose() => _written.Dispose();

    /// <summary>However the one visitor was read, each of their photos is found, and the other one's aren't.</summary>
    [TestCase("woman in the blue top", "1,2,3,4")]
    [TestCase("lady,blue shirt", "1,2,3,4")]
    [TestCase("blue top", "1,2,3,4")]
    [TestCase("woman", "1,2,3,4")]
    [TestCase("guy in the orange coat", "6")]
    [TestCase("man in the blue top", "")]
    [TestCase("woman in the orange jacket", "")]
    [TestCase("woman in a blue dress,man in an orange jacket", "1,2,3,4,6")]
    public void AWordThatWavers_ShutsNoPhotoOut(string words, string photos) =>
        Assert.That(Numbers(words.Split(',')), Is.EqualTo(photos));

    /// <summary>What they did or held is of the one photo that shows it.</summary>
    [Test]
    public void WhatTheyHeld_IsOfItsOwnPhoto()
    {
        _written.PlantVisit("22-00-00", (0, [Read("man 1", "man", "red", "shirt") with { Holds = "a ladder" }]),
            (5, [Read("man 1", "person", "red", "shirt")]));

        Assert.That(Numbers("man with a ladder"), Is.EqualTo("1"));
        Assert.That(Numbers("man in a red shirt"), Is.EqualTo("1,2"));
    }

    /// <summary>
    /// Somebody nobody could call a man or a woman is found by their clothes, and never by that word alone.
    /// </summary>
    [TestCase("woman in a green hoodie", "1")]
    [TestCase("green hoodie", "1")]
    [TestCase("woman in a green shirt", "1")]
    [TestCase("green trousers", "")]
    [TestCase("child", "")]
    public void WhoWasOnlyEverAPerson_IsFoundByTheirClothes(string words, string photos)
    {
        _written.PlantVisit("22-00-00", (0, [Read("person 1", "person", "green", "hoodie")]));

        Assert.That(Numbers(words), Is.EqualTo(photos));
    }

    /// <summary>A number is somebody's in one event, and who may be no person stays out when asked.</summary>
    [Test]
    public void ANumberElsewhere_IsAnotherOne()
    {
        _written.PlantVisit("22-00-00", (0, [Read("person 1", "person", "red", "shirt")]),
            (5, [Read("person 2", "woman", "blue", "shirt"), Read(null, "man", "blue", "shirt")]),
            (10, [Read("person 2", "person", "blue", "shirt") with { MayBeAnimal = true }]));

        Assert.That(Numbers("woman in the blue top"), Is.EqualTo("1,2,3,4,2,3"));
        Assert.That(Numbers(["woman in the blue top"], onlySure: true), Is.EqualTo("1,2,3,4,2"));
    }

    /// <summary>
    /// A model calls one garment a top now and a dress then, so either opens both, in the colour asked for alone.
    /// Trousers and a coat are no such garment.
    /// </summary>
    [TestCase("woman in the red top", "1,2,3")]
    [TestCase("red dress", "1,2,3")]
    [TestCase("red jumper", "1,2,3,4")]
    [TestCase("blue dress", "")]
    [TestCase("red trousers", "")]
    [TestCase("red coat", "3,4")]
    public void ATopADressAndAJumper_OpenEachOther(string words, string photos)
    {
        using var written = new WrittenEvents();
        written.PlantVisit("22-00-00", (0, [Read("woman 1", "woman", "red", "dress")]),
            (5, [Read("woman 2", "woman", "red", "shirt")]), (10, [Read("woman 3", "woman", "red", "hoodie")]),
            (15, [Read("man 4", "man", "red", "coat")]));

        var found = written.Pictures.Find(new PhotoSearch(Search([words]), OnlySure: false), CancellationToken.None);

        Assert.That(string.Join(',', found.Photos.Select(photo => photo.Number)), Is.EqualTo(photos));
    }

    /// <summary>The look-up of events finds the visit by the same words.</summary>
    [TestCase("woman in the blue dress", true)]
    [TestCase("woman in the orange jacket", false)]
    public void TheEvent_IsFoundLikewise(string words, bool isFound)
    {
        var lines = _written.Events.Find(Search([words]), CancellationToken.None).Lines;

        Assert.That(lines, Has.Count.EqualTo(isFound ? 1 : 0));
    }

    /// <summary>Who was a woman on one photo and in a shirt on another is the one in the shirt.</summary>
    [Test]
    public void TheEvent_IsFoundByAWordOfAnotherPhoto()
    {
        _written.PlantVisit("22-00-00", (0, [Read("person 1", "woman", "cannot_tell", "cannot_tell")]),
            (5, [Read("person 1", "person", "green", "shirt")]));

        var lines = _written.Events.Find(Search(["woman in the green shirt"]), CancellationToken.None).Lines;

        Assert.That(lines.Single(), Does.Contain("22-00-00").And.Contain("green shirt"));
    }

    private string Numbers(params string[] words) => Numbers(words, onlySure: false);

    private string Numbers(string[] words, bool onlySure)
    {
        var found = _written.Pictures.Find(new PhotoSearch(Search(words), onlySure), CancellationToken.None);
        return string.Join(',', found.Photos.Select(photo => photo.Number));
    }

    private static EventSearch Search(string[] words)
    {
        EventSearch.TryParse(("", "", ""), words, PeopleWanted.Any, default, out var what);
        return what;
    }

    private static KeptPerson Read(string? name, string kind, string colour, string clothing) =>
        WrittenEvents.Wearing(colour, clothing) with { Name = name, Kind = kind };
}
