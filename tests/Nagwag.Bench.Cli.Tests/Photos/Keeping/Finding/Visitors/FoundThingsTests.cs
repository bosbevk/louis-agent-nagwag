using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;
using Nagwag.Packs.Watch.Movements.Keeping.Finding;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Pictures;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Tools;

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
    [TestCase("vehicle", "1,2,5")]
    [TestCase("black sedan", "2")]
    public void AThing_IsFoundByTheFindersWordToo(string words, string photos)
    {
        var search = new PhotoSearch(Search(words), OnlySure: false);
        var found = _written.Pictures.Find(search, CancellationToken.None).Photos;

        Assert.That(string.Join(',', found.Select(photo => photo.Number)), Is.EqualTo(photos));
    }

    /// <summary>
    /// Of a car in a photo every half second one opens of every few seconds, over the whole time, and never more than
    /// twelve. The rest is counted.
    /// </summary>
    [TestCase(12, "1,6,11")]
    [TestCase(200, "1,31,56,61,91,116,121,151,176,181,191,196")]
    public void ACarInEachHalfSecond_OpensOnceInAFewSeconds(int seen, string photos)
    {
        using var written = new WrittenEvents { SecondsApart = 0.5 };
        written.PlantThings("21-00-00", [.. Enumerable.Repeat<(string[], KeptFind[]?, KeptFind[]?)>(
            ([], [], [Find("car", 0.96)]), seen)]);

        var found = written.Pictures.Find(new PhotoSearch(Search("car"), OnlySure: false), CancellationToken.None);

        Assert.That(string.Join(',', found.Photos.Select(photo => photo.Number)), Is.EqualTo(photos));
        Assert.That(found.Photos.Count + found.More, Is.EqualTo(seen));
        Assert.That(found.Photos.All(photo => photo.Sight?.Boxes.Count == 1), Is.True);
    }

    /// <summary>
    /// As in a kept event of today: of 154 photos half a second apart the finder has two cars on one,
    /// and that one opens with two boxes, whatever the model went on naming.
    /// </summary>
    [TestCase("car")]
    [TestCase("vehicle")]
    [TestCase("sedan")]
    public void TwoCarsOnOnePhotoOfAnEvent_OpenThatOne(string word)
    {
        using var written = new WrittenEvents { SecondsApart = 0.5 };
        written.PlantThings("14-35-30", [.. Enumerable.Range(1, 154).Select<int, (string[], KeptFind[]?, KeptFind[]?)>(
            number => (number > 148 ? ["grey sedan"] : [], [],
                number == 149 ? [Find("car", 0.96), Find("car", 0.94)] : []))]);

        var found = written.Pictures.Find(new PhotoSearch(Search(word), OnlySure: false), CancellationToken.None);

        Assert.That(found.Photos.Select(photo => photo.Number), Is.EqualTo(new[] { 149 }));
        Assert.That(found.Photos[0].Sight?.Boxes, Has.Count.EqualTo(2));
    }

    /// <summary>Of two photos of one moment the one with a box opens, not the one without.</summary>
    [Test]
    public void OfTwoCloseTogether_TheOneWithABoxOpens()
    {
        using var written = new WrittenEvents { SecondsApart = 0.5 };
        written.PlantThings("21-00-00", (["silver car"], null, null), ([], [], [Find("car", 0.96)]));

        var found = written.Pictures.Find(new PhotoSearch(Search("car"), OnlySure: false), CancellationToken.None);

        Assert.That(found.Photos.Select(photo => photo.Number), Is.EqualTo(new[] { 2 }));
        Assert.That(found.More, Is.EqualTo(1));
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

    /// <summary>
    /// One photo can't tell a parked car from one that drives, so the answer doesn't say parked. It is still found by
    /// that word, and anything else the car does stays.
    /// </summary>
    [TestCase("silver sedan", "silver sedan: is parked", "vehicle silver sedan cannot_tell large")]
    [TestCase("parked car", "silver sedan: Parked", "car vehicle silver sedan cannot_tell large")]
    [TestCase("car", "silver sedan: a parked car", "vehicle silver sedan cannot_tell large a car")]
    [TestCase("car", "silver sedan: is parked with a door open",
        "car vehicle silver sedan cannot_tell large with a door open")]
    public void AParkedCar_IsNotToldAsParked(string words, string read, string told)
    {
        using var written = new WrittenEvents();
        written.PlantThings("21-00-00", ([read], [], [Find("car", 0.95)]));

        var found = written.Pictures.Find(new PhotoSearch(Search(words), OnlySure: false), CancellationToken.None);

        Assert.That(found.Photos.Single().Words, Is.EqualTo(told));
    }

    /// <summary>The look-up of events goes by the same words.</summary>
    [TestCase("car", 1)]
    [TestCase("dog", 1)]
    [TestCase("bus", 0)]
    public void TheEvent_IsFoundLikewise(string words, int events) =>
        Assert.That(_written.Events.Find(Search(words), CancellationToken.None).Lines, Has.Count.EqualTo(events));

    /// <summary>
    /// An animal the finder found and the model never named is found by its word. One kept as another kind is too, and
    /// the answer then says that it doesn't fit and which kind it is.
    /// </summary>
    [TestCase("dog", "dog", "Kept events that fit: 1")]
    [TestCase("dog", "cat", "Nothing fits all that they asked for.")]
    public async Task AnAnimalOnlyTheFinderSaw_IsFound(string asked, string kept, string head)
    {
        using var written = new WrittenEvents();
        written.PlantThings("20-17-50", ([], [Find(kept, 0.5)], []));

        var told = await new EventTools(() => written.Events).FindEvents(words: [asked]);

        Assert.That(told, Does.Contain(head).And.Contain($"{kept} animal"));
    }

    private static EventSearch Search(string words)
    {
        EventSearch.TryParse(("", "", ""), [words], PeopleWanted.Any, default, out var what);
        return what;
    }

    private static KeptFind Find(string kind, double sure) => new(kind, sure, new KeptBox(0.1, 0.1, 0.2, 0.2));
}
