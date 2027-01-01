using System.Globalization;
using System.Xml.Linq;
using Nagwag.Bench.Cli.Photos.Keeping.Saving;
using Nagwag.Bench.Cli.Photos.Keeping.Scenes;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds.Placing;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds.Reading;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.People.Postures;

namespace Nagwag.Bench.Cli.Tests.Photos.Keeping.Finding;

/// <summary>What the watch writes of a scene, looked up again: nothing is lost, and nothing more comes along.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class WrittenScenesTests : IDisposable
{
    private const string Place = """
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 200 120" data-far-above="60" data-close-below="95">
        <path id="gravel" class="ground" fill="#b9b1a3" d="M60 45L110 45 150 120 30 120Z"/>
        <circle id="water-tank" class="thing" cx="160" cy="60" r="15" fill="#4d7f6b"/>
        </svg>
        """;

    private static readonly DateTimeOffset Began = new(2026, 12, 31, 18, 15, 3, TimeSpan.Zero);

    private readonly WrittenEvents _written = new();

    /// <inheritdoc />
    public void Dispose() => _written.Dispose();

    /// <summary>
    /// The newest look's scene is given word for word, and its drawing with every part. The person's own drawing and
    /// the names of the photos stay behind.
    /// </summary>
    [Test]
    public async Task TheNewestScene_IsGivenWhole_WithoutThePersonsPlace()
    {
        var newest = Scene(2, "looks under the bench");
        await using (var kept = _written.Open())
        {
            foreach (var (number, scene) in new[] { (1, Scene(1, "waves")), (2, newest) })
            {
                _ = kept.KeepAsync(new PhotoEvent(Began, NoticingSensors.Radar), WrittenEvents.Photo(number));
                kept.KeepScene(scene);
            }
        }

        var (read, drawing) = (_written.Read(), _written.Read(asDrawing: true));

        Assert.That(newest.ForPerson, Does.Contain("water-tank"), "the person's own has their place");
        Assert.That(read, Does.Contain($"Scene: {newest.Json}").And.Not.Contain(".jpg").And.Not.Contain("water-tank"));
        Assert.That(ListParts(drawing), Is.EqualTo(ListParts(newest.ForModel)).And.Length.GreaterThan(5));
        Assert.That(drawing, Does.Not.Contain("water-tank").And.Not.Contain("#b9b1a3"));
    }

    /// <summary>Somebody who looks the scene up all the time never costs one that is written meanwhile.</summary>
    [Test]
    [Repeat(5)]
    public async Task AReader_NeverCostsAScene()
    {
        await _written.WriteAsync();
        var files = new SceneFiles(EventPaths.OfNew(_written.Folder));
        var scene = Scene(1, "waves");
        using var over = new CancellationTokenSource();
        var reading = Task.Run(() =>
        {
            while (!over.IsCancellationRequested) _ = (_written.Read(), _written.Read(asDrawing: true));
        });

        var failed = 0;
        for (var turn = 0; turn < 60; turn++)
        {
            try
            {
                files.Add(scene, "photo-1.jpg");
            }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
            {
                failed++;
            }
        }

        await over.CancelAsync();
        await reading;
        Assert.That(failed, Is.Zero);
    }

    /// <summary>A man who does this and came from the left, as the watch hands it over for this photo.</summary>
    private static PhotoScene Scene(long photo, string does)
    {
        var background = BackgroundFile.Parse(Place).Background!;
        var id = new SceneId(SceneIdKind.Person, 1);
        var man = new ScenePerson(id, SceneCertainty.Sure, new SceneSeen(Began, At(40), ScenePresence.Here),
            ScenePlace.PlaceOf(Box(45), background))
        {
            Word = PersonWord.Man,
            Looks = new PersonLooks(ClothingKind.Jacket, ClothingColour.Red, HatKind.Cap, ShoeKind.Boots,
                CarriedThing.Bag),
            Posture = PersonPosture.BentDown,
            Does = does
        };
        SeenPoint[] way = [new(At(0), null), new(At(1), Box(4)), new(At(8), Box(25)), new(At(15), Box(45))];
        var scene = new Scene(At(40), background)
        {
            Place = "Yard behind the farm stall",
            People = [man],
            Happened = [new SceneHappening(At(1), id, "came into view", SceneSource.Program)],
            Moved = [new SceneMove(id, way)],
            News = [new SceneNews(At(2), id)],
            CannotSee = "behind the shed, where it's dark"
        };
        var sheet = new SceneFit(at => at.ToString("HH:mm:ss", CultureInfo.InvariantCulture), SceneLimits.Default)
            .Fit(scene);
        return new PhotoScene(photo, At(photo), false, SceneJson.Write(sheet), SceneText.Write(sheet),
            SceneSvg.WriteForModel(sheet), SceneSvg.Write(sheet));
    }

    /// <summary>The size of a drawing and each part of it, in order.</summary>
    private static string[] ListParts(string drawing)
    {
        var svg = XElement.Parse(drawing);
        return [svg.Attribute("viewBox")!.Value, .. svg.Elements().Select(part => part.ToString())];
    }

    private static DateTimeOffset At(double seconds) => Began.AddSeconds(seconds);

    /// <summary>Where somebody stands whose middle is here, in percent of the picture.</summary>
    private static ViewArea Box(double middle) => new(middle / 100 - 0.04, 0.46, 0.08, 0.24);
}
