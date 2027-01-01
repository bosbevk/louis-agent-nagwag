using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;
using Nagwag.Packs.Watch.Movements.Keeping.Finding;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Pictures;

namespace Nagwag.Bench.Cli.Tests.Photos.Keeping.Finding.Visitors;

/// <summary>
/// "Show me all photos with a car", where a model wrote "black sedan": the finder's own word for a vehicle or an
/// animal finds the photo too, as long as it is sure enough for a box.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class FoundThingsTests : IDisposable
{
    private readonly WrittenEvents _written = new();

    /// <summary>
    /// A car nothing looked for, one that was found, an empty gate the model still calls a car's, a faint truck, and a
    /// truck with a dog.
    /// </summary>
    public FoundThingsTests() => _written.PlantThings("21-00-00",
        (["silver sedan"], null, null),
        (["black sedan"], [], [Find("car", 0.97), Find("truck", 0.17)]),
        (["black sedan"], [], []),
        ([], [], [Find("truck", 0.29)]),
        (["red lorry"], [Find("dog", 0.5)], [Find("truck", 0.3), Find("bicycle", 0.9)]));

    /// <inheritdoc />
    public void Dispose() => _written.Dispose();

    /// <summary>Each photo that shows one is found, and a find too faint for a box counts for nothing.</summary>
    [TestCase("car", "1,2")]
    [TestCase("all cars", "1,2")]
    [TestCase("black car", "2")]
    [TestCase("silver car", "1")]
    [TestCase("red car", "")]
    [TestCase("trucks", "5")]
    [TestCase("bicycle", "5")]
    [TestCase("red bicycle", "")]
    [TestCase("bus", "")]
    [TestCase("dogs", "5")]
    [TestCase("animal", "5")]
    [TestCase("vehicle", "1,2,3,5")]
    [TestCase("black sedan", "2,3")]
    public void AThing_IsFoundByTheFindersWordToo(string words, string photos)
    {
        var search = new PhotoSearch(Search(words), OnlySure: false);
        var found = _written.Pictures.Find(search, CancellationToken.None).Photos;

        Assert.That(string.Join(',', found.Select(photo => photo.Number)), Is.EqualTo(photos));
    }

    /// <summary>The photo opens with the boxes the index has, and its words say what was seen.</summary>
    [Test]
    public void TheFoundPhoto_HasItsBoxes()
    {
        var search = new PhotoSearch(Search("car"), OnlySure: false);
        var found = _written.Pictures.Find(search, CancellationToken.None).Photos;

        Assert.That(found.Select(photo => photo.Sight?.Boxes.Count), Is.EqualTo(new int?[] { null, 2 }));
        Assert.That(found[1].Words, Does.Contain("car").And.Contain("black sedan"));
    }

    /// <summary>The look-up of events goes by the same words.</summary>
    [TestCase("car", 1)]
    [TestCase("dog", 1)]
    [TestCase("bus", 0)]
    public void TheEvent_IsFoundLikewise(string words, int events) =>
        Assert.That(_written.Events.Find(Search(words), CancellationToken.None).Lines, Has.Count.EqualTo(events));

    private static EventSearch Search(string words)
    {
        EventSearch.TryParse(("", "", ""), [words], PeopleWanted.Any, default, out var what);
        return what;
    }

    private static KeptFind Find(string kind, double sure) => new(kind, sure, new KeptBox(0.1, 0.1, 0.2, 0.2));
}
