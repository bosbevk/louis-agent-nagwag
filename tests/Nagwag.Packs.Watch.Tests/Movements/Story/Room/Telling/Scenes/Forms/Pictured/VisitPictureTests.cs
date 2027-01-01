using System.Globalization;
using System.Xml.Linq;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms.Pictured;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds.Placing;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room.Telling.Scenes.Forms.Pictured;

/// <summary>
/// The person's own picture of an event: everybody who was there as a figure with a short plate, on the place, under
/// one title, and not a word more.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class VisitPictureTests
{
    private const string Black = "#1c1c1c";
    private const string Blue = "#1e56b0";
    private const string White = "#ffffff";

    private static readonly TimeZoneInfo Zone =
        TimeZoneInfo.CreateCustomTimeZone("here", TimeSpan.FromHours(2), "here", "here");

    private static readonly DateTimeOffset Began = new(2027, 1, 1, 9, 44, 4, TimeSpan.Zero);
    private static readonly ViewArea DogBox = new(0.38, 0.41, 0.15, 0.38);

    private readonly VisitPicture _picture = new(Zone);

    /// <summary>
    /// All the words of a picture are its title and each one's plate: the clothes or the animal, and the person's own
    /// times.
    /// </summary>
    [Test]
    public void TheWords_AreATitleAndAPlateForEach()
    {
        Draw(Of(), after: 0);

        var drawn = Draw(Of(Man(last: 65), Dog(first: 30, last: 40)), after: 65);

        Assert.That(ListWords(drawn), Is.EqualTo((string[])
        [
            "1 January 2027, 11:44 to 11:45", "dog", "11:44", "blue shirt", "11:44 to 11:45"
        ]));
        Assert.That(drawn.DescendantsAndSelf().Attributes("id"), Is.Empty);
        Assert.That(drawn.Descendants().Where(part => part.Name.LocalName == "title"), Is.Empty);
    }

    /// <summary>The title has the day of the person, who is hours ahead, and a night goes on past it.</summary>
    [Test]
    public void TheTitle_HasThePersonsOwnDay()
    {
        var late = new DateTimeOffset(2026, 12, 31, 21, 59, 30, TimeSpan.Zero);
        _picture.Draw(new Scene(late, SceneBackground.Blank), late, null);

        var drawn = XElement.Parse(_picture.Draw(new Scene(late, SceneBackground.Blank), late.AddMinutes(2), null));

        Assert.That(ListWords(drawn), Is.EqualTo((string[])["31 December 2026, 23:59 to 00:01"]));
    }

    /// <summary>A person is drawn where the person finder had them, in the colour of their clothes.</summary>
    [Test]
    public void APerson_IsInTheirBox_InTheColourOfTheirClothes()
    {
        var clothes = Draw(Of(Man(last: 5)), after: 5).Descendants().Single(part => Read(part, "fill") == Blue);

        Assert.That((Number(clothes, "x"), Number(clothes, "width")), Is.EqualTo((0.18 * 230, 23.0)).Within(0.01));
    }

    /// <summary>
    /// A dog keeps the last box that was drawn round it, also once it is gone. One without a box stands in the third
    /// that the Looking agent named.
    /// </summary>
    [Test]
    public void AnAnimal_IsInTheLastBoxFound([Values] bool isFound)
    {
        var found = isFound ? new FoundInPhoto([Find("person", new(0, 0, 0.2, 0.9)), Find("dog", DogBox)]) : null;
        Draw(Of(Dog(first: 0, last: 5)), after: 5, found);

        // The finder has another dog now, and this look shows none.
        var later = Draw(Of(Dog(first: 0, last: 5)), after: 10, new FoundInPhoto([Find("dog", new(0, 0, 0.1, 0.1))]));

        var head = later.Descendants().First(part => part.Name.LocalName == "circle" && Read(part, "fill") == Black);
        var left = (Number(head, "cx") - Number(head, "r")) / 230;
        Assert.That(left, Is.EqualTo(isFound ? DogBox.Left : 0.45).Within(0.001));
    }

    /// <summary>Two animals never share a box: each gets the one of its name, whichever is found first.</summary>
    [Test]
    public void TwoAnimals_GetABoxEach()
    {
        var cat = Dog(first: 0, last: 5) with { Id = new SceneId(SceneIdKind.Animal, 2), Name = "cat" };
        var found = new FoundInPhoto([Find("cat", new(0.6, 0.6, 0.1, 0.1)), Find("dog", DogBox)]);
        var boxes = new FoundBoxes();
        var scene = Of(Dog(first: 0, last: 5), cat);

        boxes.Note(scene, At(5), found);

        Assert.That(boxes.Place(scene.Animals).Select(one => one.Area),
            Is.EqualTo((ViewArea[])[DogBox, new(0.6, 0.6, 0.1, 0.1)]));
    }

    /// <summary>A vehicle gets the box of one the finder is sure enough of, and has wheels.</summary>
    [TestCase(0.8, 0.6)]
    [TestCase(0.1, 5.0 / 6 - 0.11)]
    public void AVehicle_IsInABoxThatIsSureEnough(double sure, double left)
    {
        var van = Thing("white van", SceneIdKind.Vehicle, StorySpot.Right) with { Colour = ClothingColour.White };
        var found = new FoundInPhoto([], [new PhotoFind("car", sure, new ViewArea(0.6, 0.35, 0.3, 0.25))]);

        var drawn = Draw(Of(van), after: 0, found);

        Assert.That(ListWords(drawn)[1], Is.EqualTo("van"));
        Assert.That(drawn.Descendants().Count(part => part.Name.LocalName == "circle"), Is.EqualTo(2));
        var body = drawn.Descendants().Where(part => Read(part, "fill") == White && part.Parent != drawn)
            .Min(part => Number(part, "x"));
        Assert.That(body, Is.EqualTo(left * 230).Within(0.01));
    }

    /// <summary>Whoever is gone is paler, and lies behind whoever is there.</summary>
    [Test]
    public void WhoeverIsGone_IsPaler_AndBehind()
    {
        var gone = Man(last: 5) with { Seen = new SceneSeen(Began, At(5), ScenePresence.Gone) };
        var dog = Dog(first: 0, last: 10) with { Seen = new SceneSeen(Began, At(10), ScenePresence.Here) };

        var paints = Draw(Of(gone, dog), after: 10).Descendants().Attributes("fill").Select(one => one.Value).ToList();

        Assert.That(paints, Has.None.EqualTo(Blue).And.Some.EqualTo(Black));
        Assert.That(paints.IndexOf("#99b2db"), Is.InRange(0, paints.IndexOf(Black)), string.Join(' ', paints));
    }

    /// <summary>One who only may be there has a dashed line, and the plate says so and not what they wear.</summary>
    [Test]
    public void AMaybe_SaysSo()
    {
        var drawn = Draw(Of(Man(last: 5) with { Certainty = SceneCertainty.Maybe }), after: 5);

        Assert.That(ListWords(drawn)[1], Is.EqualTo("maybe a person"));
        Assert.That(drawn.Descendants().Attributes("stroke-dasharray").Count(), Is.EqualTo(1));
    }

    /// <summary>
    /// What a model called somebody or something never gets on the picture: a thing has a plain word of ours, or isn't
    /// drawn. Clothes that weren't seen give the word for the person.
    /// </summary>
    [TestCase("small red backpack", "backpack, 11:44, woman, 11:44")]
    [TestCase("garage door", "door, woman, 11:44")]
    [TestCase("sign saying thief", "woman, 11:44")]
    [TestCase("metal fence", "woman, 11:44")]
    public void AThing_HasOnlyAWordOfOurs(string said, string words)
    {
        var unseen = Man(last: 0) with { Looks = null, Word = PersonWord.Woman };

        var drawn = Draw(Of(Thing(said), unseen), after: 0);

        Assert.That(string.Join(", ", ListWords(drawn).Skip(1)), Is.EqualTo(words));
    }

    /// <summary>
    /// With no drawing of the place there is a plain ground under a plain sky, with a fence on it. On the person's own
    /// drawing, which comes first, nothing guessed of the place is added.
    /// </summary>
    [Test]
    public void ThePlace_IsThePersonsDrawing_OrAPlainGround([Values] bool hasDrawing)
    {
        var background = hasDrawing ? Yard.Background : SceneBackground.Blank;
        var bare = Count(Of());
        var fenced = Count(Of(Thing("metal fence"), Thing("brick wall")));

        Assert.That(bare, Is.EqualTo(hasDrawing ? Yard.Background.Shapes.Count : 2));
        Assert.That(fenced - bare, hasDrawing ? Is.Zero : Is.GreaterThan(5));

        // All but the title's own band and line.
        int Count(Scene scene) => XElement.Parse(new VisitPicture(Zone).Draw(scene with { Background = background },
            Began, null)).Descendants().Count(part => part.Name.LocalName is "rect" or "path" or "circle") - 1;
    }

    private XElement Draw(Scene scene, double after, FoundInPhoto? found = null) =>
        XElement.Parse(_picture.Draw(scene, At(after), found));

    private static Scene Of(params ISceneEntry[] all) => new(Began, SceneBackground.Blank)
    {
        People = [.. all.OfType<ScenePerson>()],
        Animals = [.. all.OfType<SceneAnimal>()],
        Things = [.. all.OfType<SceneThing>()]
    };

    private static ScenePerson Man(double last) => new(new SceneId(SceneIdKind.Person, 1), SceneCertainty.Sure,
        new SceneSeen(Began, At(last), ScenePresence.Here),
        ScenePlace.PlaceOf(new ViewArea(0.18, 0.37, 0.1, 0.56), SceneBackground.Blank))
    {
        Looks = new PersonLooks(ClothingKind.Shirt, ClothingColour.Blue, HatKind.None, ShoeKind.Shoes,
            CarriedThing.Nothing),
        Does = "walks past the fence"
    };

    private static SceneAnimal Dog(double first, double last) => new(new SceneId(SceneIdKind.Animal, 1),
        SceneCertainty.Sure, new SceneSeen(At(first), At(last), ScenePresence.Here),
        ScenePlace.GuessOf(StorySpot.Middle)) { Name = "black dog", Colour = ClothingColour.Black };

    private static SceneThing Thing(string name, SceneIdKind kind = SceneIdKind.Thing,
        StorySpot spot = StorySpot.Middle) => new(new SceneId(kind, 1), SceneCertainty.Sure,
        new SceneSeen(Began, Began, ScenePresence.Here), ScenePlace.GuessOf(spot)) { Name = name };

    private static PhotoFind Find(string kind, ViewArea area) => new(kind, 0.9, area);

    private static DateTimeOffset At(double seconds) => Began.AddSeconds(seconds);

    private static string[] ListWords(XElement drawn) =>
        [.. drawn.Descendants().Where(part => part.Name.LocalName == "text").Select(part => part.Value)];

    private static string? Read(XElement part, string name) => part.Attribute(name)?.Value;

    private static double Number(XElement part, string name) =>
        double.Parse(Read(part, name)!, CultureInfo.InvariantCulture);
}
