using System.Globalization;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds.Placing;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds.Reading;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Details;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.People.Postures;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room.Telling.Scenes;

/// <summary>An invented farm yard with a shed, a tank and a bench, and one evening in it.</summary>
internal static class Yard
{
    /// <summary>The drawing of it, as its file would be.</summary>
    public const string File = """
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 200 120" data-far-above="60" data-close-below="95">
        <rect id="sky" width="200" height="120" fill="#dde6ee"/>
        <path id="lawn" class="ground" fill="#6a9a4a" d="M0 45H200V120H0Z"/>
        <path id="gravel" class="ground" fill="#b9b1a3" d="M60 45L110 45 150 120 30 120Z"/>
        <rect id="tool-shed" class="thing" x="10" y="30" width="40" height="30" fill="#8a5a3c"/>
        <circle id="water-tank" class="thing" cx="160" cy="60" r="15" fill="#4d7f6b"/>
        <path id="bench" class="thing" fill="none" stroke="#5b4a3a" d="M120 78L140 78"/>
        </svg>
        """;

    /// <summary>When the evening starts.</summary>
    public static readonly DateTimeOffset Start = new(2026, 3, 4, 18, 20, 0, TimeSpan.Zero);

    /// <summary>The background, read as the program reads it.</summary>
    public static SceneBackground Background { get; } = BackgroundFile.Parse(File).Background!;

    /// <summary>So many seconds into it.</summary>
    public static DateTimeOffset At(double seconds) => Start.AddSeconds(seconds);

    /// <summary>A time as the person reads it.</summary>
    public static string TellTime(DateTimeOffset at) => at.ToString("HH:mm:ss", CultureInfo.InvariantCulture);

    /// <summary>The place of somebody whose feet are here, in percent of the picture, and who is this high.</summary>
    public static ViewArea Box(double middle, double feet, double high) =>
        new(middle / 100 - high / 600, (feet - high) / 100, high / 300, high / 100);

    /// <summary>Seen all the while until now.</summary>
    public static SceneSeen Seen(double since, double last, ScenePresence presence = ScenePresence.Here) =>
        new(At(since), At(last), presence);

    /// <summary>A person of whom nothing but a box is known.</summary>
    public static ScenePerson Person(int number, SceneCertainty certainty = SceneCertainty.Sure, double middle = 45) =>
        new(new SceneId(SceneIdKind.Person, number), certainty, Seen(number, 40),
            ScenePlace.PlaceOf(Box(middle, 70, 24), Background));

    /// <summary>One sure person, a maybe, a dog, a backpack and a car, with the way the person went.</summary>
    public static Scene Evening()
    {
        var man = Person(1) with
        {
            Word = PersonWord.Man,
            Looks = new PersonLooks(ClothingKind.Jacket, ClothingColour.Red, HatKind.Cap, ShoeKind.CannotTell,
                CarriedThing.CannotTell),
            Details = new PersonDetails(HairKind.CannotTell, FaceKind.Glasses, AgeKind.Adult),
            Posture = PersonPosture.BentDown,
            Does = "looks under the bench"
        };
        var maybe = Person(2, SceneCertainty.Maybe) with { Place = ScenePlace.GuessOf(StorySpot.Left) };
        var dog = new SceneAnimal(new SceneId(SceneIdKind.Animal, 1), SceneCertainty.Sure, Seen(12, 40),
            ScenePlace.PlaceOf(Box(15, 85, 12), Background))
        {
            Name = "dog",
            Colour = ClothingColour.Brown
        };
        var bag = new SceneThing(new SceneId(SceneIdKind.Thing, 1), SceneCertainty.Sure, Seen(20, 40),
            ScenePlace.PlaceOf(Box(66, 66, 6), Background))
        {
            Name = "backpack",
            HeldBy = man.Id
        };
        var car = new SceneThing(new SceneId(SceneIdKind.Vehicle, 1), SceneCertainty.Maybe, Seen(0, 40),
            ScenePlace.PlaceOf(Box(88, 60, 15), Background))
        {
            Name = "car",
            NamedBy = SceneSource.RfDetr
        };
        return new Scene(At(40), Background)
        {
            Place = "Yard behind the farm stall",
            Light = SceneLight.Dusk,
            People = [man, maybe],
            Animals = [dog],
            Things = [bag, car],
            Happened =
            [
                new SceneHappening(At(1), man.Id, "came into view", SceneSource.Program),
                new SceneHappening(At(22), man.Id, "puts down a backpack", SceneSource.LookingAgent)
            ],
            Moved =
            [
                new SceneMove(man.Id,
                    [Point(0, null), Point(1, 4), Point(8, 25), Point(15, 45), Point(30, 46), Point(40, 45)])
            ],
            News = [new SceneNews(At(2), maybe.Id)],
            CannotSee = "behind the shed"
        };
    }

    /// <summary>Where somebody was at that second, or that the photo doesn't show them.</summary>
    public static SeenPoint Point(double second, double? middle, double high = 24) =>
        new(At(second), middle is { } at ? Box(at, 70, high) : null);

    /// <summary>The scene in all three forms: text, JSON and SVG.</summary>
    public static string[] Write(Scene scene)
    {
        var sheet = new SceneFit(TellTime, SceneLimits.Default).Fit(scene);
        return [SceneText.Write(sheet), SceneJson.Write(sheet), SceneSvg.Write(sheet)];
    }
}
