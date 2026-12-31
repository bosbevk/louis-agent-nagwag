using System.Globalization;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds.Placing;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds.Reading;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Bench.Checks.Scenes.Written;

/// <summary>The invented farm yard every written scene is in, and the short ways to put somebody there.</summary>
internal static class FarmYard
{
    /// <summary>The drawing of the yard, as its file would be.</summary>
    private const string File = """
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 230 130" data-far-above="66" data-close-below="104">
        <rect id="sky" width="230" height="130" fill="#cfd9e4"/>
        <path id="hills" fill="#8fa08c" d="M0 40L50 28 110 38 170 25 230 40 230 50 0 50Z"/>
        <path id="field" class="ground" fill="#a9b77a" d="M0 48H230V64H0Z"/>
        <path id="lawn" class="ground" fill="#6f9a52" d="M0 64H230V130H0Z"/>
        <path id="gravel-drive" class="ground" fill="#b9b2a5" d="M95 64L135 64 170 130 60 130Z"/>
        <path id="paved-step" class="ground" fill="#c9c4bb" d="M0 112H48V130H0Z"/>
        <rect id="barn" class="thing" x="6" y="26" width="56" height="44" fill="#8c4a3a"/>
        <rect id="barn-door" class="thing" x="24" y="44" width="18" height="26" fill="#5d3227"/>
        <path id="wooden-fence" class="thing" fill="none" stroke="#7a6248" d="M62 66L95 66"/>
        <rect id="gate" class="thing" x="95" y="52" width="40" height="14" fill="#9a9a92"/>
        <rect id="garden-wall" class="thing" x="135" y="50" width="95" height="18" fill="#c8b79c"/>
        <circle id="water-tank" class="thing" cx="208" cy="62" r="13" fill="#4f7d68"/>
        <rect id="lamp-post" class="thing" x="142" y="24" width="2" height="48" fill="#444444"/>
        <path id="bench" class="thing" fill="none" stroke="#5b4a3a" d="M184 96L208 96"/>
        </svg>
        """;

    /// <summary>When every scene starts.</summary>
    private static readonly DateTimeOffset Start = new(2026, 3, 4, 20, 14, 0, TimeSpan.Zero);

    /// <summary>The background, read as the program reads it.</summary>
    private static readonly SceneBackground Background = BackgroundFile.Parse(File).Background!;

    /// <summary>So many seconds into the scene.</summary>
    public static DateTimeOffset At(double seconds) => Start.AddSeconds(seconds);

    /// <summary>A time as the reader reads it.</summary>
    public static string TellTime(DateTimeOffset at) => at.ToString("HH:mm:ss", CultureInfo.InvariantCulture);

    /// <summary>The empty yard, a minute in.</summary>
    public static Scene Empty(SceneLight light = SceneLight.LampLight) => new(At(60), Background)
    {
        Place = "Yard behind the barn",
        Light = light
    };

    /// <summary>The id of a person, an animal, a thing or a vehicle.</summary>
    public static SceneId Id(SceneIdKind kind, int number = 1) => new(kind, number);

    /// <summary>A sure person seen from this second on, by the feet and height in percent of the picture.</summary>
    public static ScenePerson Person(int number, double since, double middle, double feet, double high = 26) =>
        new(Id(SceneIdKind.Person, number), SceneCertainty.Sure, Seen(since), Place(middle, feet, high));

    /// <summary>Seen from this second until now.</summary>
    public static SceneSeen Seen(double since, double last = 60, ScenePresence presence = ScenePresence.Here) =>
        new(At(since), At(last), presence);

    /// <summary>The place of a box.</summary>
    public static ScenePlace Place(double middle, double feet, double high) =>
        ScenePlace.PlaceOf(Box(middle, feet, high), Background);

    /// <summary>A place the Looking agent alone gave, so there is no box.</summary>
    public static ScenePlace GuessedPlace(StorySpot spot) => ScenePlace.GuessOf(spot);

    /// <summary>Clothes, a hat and shoes, with nothing said of what is carried.</summary>
    public static PersonLooks Wears(ClothingKind clothing, ClothingColour colour, HatKind hat = HatKind.None) =>
        new(clothing, colour, hat, ShoeKind.CannotTell, CarriedThing.CannotTell);

    /// <summary>What the program saw happen.</summary>
    public static SceneHappening Happened(double second, SceneId who, string words) =>
        new(At(second), who, words, SceneSource.Program);

    /// <summary>What the Looking agent says happened.</summary>
    public static SceneHappening Seems(double second, SceneId who, string words) =>
        new(At(second), who, words, SceneSource.LookingAgent);

    /// <summary>Somebody's way, by where their middle was at each second.</summary>
    public static SceneMove Way(SceneId who, double feet, params (double Second, double Middle)[] points) =>
        new(who, [.. points.Select(point => new SeenPoint(At(point.Second), Box(point.Middle, feet, 26)))]);

    private static ViewArea Box(double middle, double feet, double high) =>
        new(middle / 100 - high / 600, (feet - high) / 100, high / 300, high / 100);
}
