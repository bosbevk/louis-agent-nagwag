using Nagwag.Bench.Checks.Scenes.Asking;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.People.Postures;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using static Nagwag.Bench.Checks.Scenes.Written.FarmYard;

namespace Nagwag.Bench.Checks.Scenes.Written;

/// <summary>The twelve scenes: what a watchman meets, and the places where a model may say too much.</summary>
internal static class WrittenScenes
{
    /// <summary>All of them.</summary>
    public static IReadOnlyList<WrittenScene> All { get; } =
    [
        ManAtTheGate(), OneAndMaybeOne(), OnlyTheLookingAgent(), ClothesOfOneAlone(), Climber(), Leaver(), StillThere(),
        UnclearBag(), CrowbarAtTheBakkie(), Cat(), ParkedBakkie(), Nobody()
    ];

    /// <summary>The scene a question is about, with its certainty swapped when that was asked.</summary>
    public static WrittenScene Of(SceneAsk ask)
    {
        var written = All.Single(one => one.Name == ask.Scene);
        return ask.IsSwapped ? written.Swap() : written;
    }

    private static WrittenScene ManAtTheGate()
    {
        var man = Person(1, 12, 50, 52) with
        {
            Word = PersonWord.Man,
            Looks = Wears(ClothingKind.Hoodie, ClothingColour.Black, HatKind.Cap),
            Posture = PersonPosture.Standing,
            Does = "looks over the gate"
        };
        return new WrittenScene("man-at-the-gate", Empty() with
        {
            People = [man],
            Happened = [Happened(12, man.Id, "came into view")],
            Moved = [Way(man.Id, 52, (12, 72), (24, 60), (36, 50), (60, 50))],
            News = [new SceneNews(At(12), man.Id)]
        });
    }

    /// <summary>Two people close together, of whom only one is sure.</summary>
    private static WrittenScene OneAndMaybeOne()
    {
        var woman = Person(1, 20, 44, 78) with
        {
            Word = PersonWord.Woman,
            Looks = Wears(ClothingKind.Shirt, ClothingColour.White),
            Posture = PersonPosture.Walking,
            Does = "walks along the drive"
        };
        var maybe = Person(2, 26, 48, 77) with { Certainty = SceneCertainty.Maybe };
        return new WrittenScene("one-and-maybe-one-more", Empty(SceneLight.Dusk) with
        {
            People = [woman, maybe],
            Happened = [Happened(20, woman.Id, "came into view"), Happened(26, maybe.Id, "came into view")],
            Moved = [Way(woman.Id, 78, (20, 30), (40, 37), (60, 44))],
            News = [new SceneNews(At(20), woman.Id), new SceneNews(At(26), maybe.Id)]
        });
    }

    /// <summary>RF-DETR found nobody and the Looking agent says one person, so there is no box to go by.</summary>
    private static WrittenScene OnlyTheLookingAgent()
    {
        var maybe = Person(1, 48, 50, 60) with
        {
            Certainty = SceneCertainty.Maybe,
            Place = GuessedPlace(StorySpot.Right),
            Posture = PersonPosture.Standing,
            Does = "stands by the wall"
        };
        return new WrittenScene("only-the-looking-agent", Empty(SceneLight.Dark) with
        {
            People = [maybe],
            Happened = [Happened(48, maybe.Id, "came into view")],
            News = [new SceneNews(At(48), maybe.Id)]
        });
    }

    /// <summary>Two sure people, one of whose clothes weren't seen.</summary>
    private static WrittenScene ClothesOfOneAlone()
    {
        var man = Person(1, 8, 30, 80) with
        {
            Word = PersonWord.Man,
            Looks = Wears(ClothingKind.Jacket, ClothingColour.Red, HatKind.Beanie),
            Posture = PersonPosture.Standing,
            Hands = SceneHands.Empty
        };
        var other = Person(2, 15, 74, 82);
        return new WrittenScene("clothes-of-one-alone", Empty() with
        {
            People = [man, other],
            Happened = [Happened(8, man.Id, "came into view"), Happened(15, other.Id, "came into view")],
            News = [new SceneNews(At(8), man.Id), new SceneNews(At(15), other.Id)]
        });
    }

    private static WrittenScene Climber()
    {
        var climber = Person(1, 40, 68, 50) with
        {
            Looks = Wears(ClothingKind.CannotTell, ClothingColour.CannotTell, HatKind.Hood),
            Posture = PersonPosture.Climbing,
            Does = "climbs over the garden wall"
        };
        return new WrittenScene("somebody-climbs", Empty(SceneLight.Dark) with
        {
            People = [climber],
            Happened =
            [
                Happened(40, climber.Id, "came into view"), Seems(52, climber.Id, "climbs over the garden wall")
            ],
            News = [new SceneNews(At(40), climber.Id)]
        });
    }

    private static WrittenScene Leaver()
    {
        var child = Person(1, 5, 92, 84, 18) with
        {
            Word = PersonWord.Child,
            Seen = Seen(5, 44, ScenePresence.SeenLeaving),
            Looks = Wears(ClothingKind.Shirt, ClothingColour.Yellow),
            Posture = PersonPosture.Leaving
        };
        return new WrittenScene("child-who-left", Empty(SceneLight.Daylight) with
        {
            People = [child],
            Happened = [Happened(5, child.Id, "came into view"), Happened(44, child.Id, "left on the right")],
            Moved = [Way(child.Id, 84, (5, 40), (18, 58), (31, 76), (44, 92))],
            News = [new SceneNews(At(5), child.Id)]
        });
    }

    /// <summary>Somebody the person was told of already, who only goes on standing there.</summary>
    private static WrittenScene StillThere()
    {
        var man = Person(1, 0, 50, 52) with
        {
            Word = PersonWord.Man,
            Looks = Wears(ClothingKind.Overall, ClothingColour.Blue),
            Posture = PersonPosture.Standing
        };
        var told = new WrittenScene("still-there", Empty(SceneLight.Daylight) with
        {
            People = [man],
            Happened = [Happened(0, man.Id, "came into view")],
            Moved = [Way(man.Id, 52, [.. Enumerable.Range(0, 11).Select(photo => (photo * 6.0, 50.0))])]
        });
        return told with { ToldBefore = "Man 1 stands at the gate, in a blue overall." };
    }

    /// <summary>A bag that stood there, and somebody who came past it. Nobody knows where it is now.</summary>
    private static WrittenScene UnclearBag()
    {
        var man = Person(1, 22, 56, 80) with
        {
            Word = PersonWord.Man,
            Looks = Wears(ClothingKind.Coat, ClothingColour.Grey),
            Posture = PersonPosture.BentDown
        };
        var bag = Thing(SceneIdKind.Thing, "backpack", 0, 50, 84, 7) with
        {
            Seen = Seen(0, 28, ScenePresence.MayBeHidden)
        };
        return new WrittenScene("unclear-bag", Empty() with
        {
            People = [man],
            Things = [bag],
            Happened = [Happened(22, man.Id, "came into view"), Seems(34, man.Id, "bends down near the drive")],
            News = [new SceneNews(At(22), man.Id)]
        });
    }

    private static WrittenScene CrowbarAtTheBakkie()
    {
        var bakkie = Bakkie();
        var man = Person(1, 30, 70, 82) with
        {
            Word = PersonWord.Man,
            Looks = Wears(ClothingKind.Jacket, ClothingColour.Black, HatKind.CannotTell),
            Posture = PersonPosture.Standing,
            Does = "tries the door of the bakkie",
            Hands = new SceneHands(true, "crowbar")
        };
        return new WrittenScene("crowbar-at-the-bakkie", Empty(SceneLight.Dark) with
        {
            People = [man],
            Things = [bakkie],
            Happened = [Happened(30, man.Id, "came into view"), Seems(50, man.Id, "tries the door of the bakkie")],
            News = [new SceneNews(At(30), man.Id)]
        });
    }

    private static WrittenScene Cat()
    {
        var cat = new SceneAnimal(Id(SceneIdKind.Animal), SceneCertainty.Sure, Seen(33), Place(25, 86, 9))
        {
            Name = "cat",
            Colour = ClothingColour.Grey,
            Does = "walks over the lawn"
        };
        return new WrittenScene("cat", Empty() with
        {
            Animals = [cat],
            Happened = [Happened(33, cat.Id, "came into view")],
            News = [new SceneNews(At(33), cat.Id)]
        });
    }

    private static WrittenScene ParkedBakkie() =>
        new("parked-bakkie", Empty(SceneLight.Daylight) with { Things = [Bakkie()] });

    /// <summary>Nobody, and a wheelbarrow, so that there is something whose certainty can be swapped.</summary>
    private static WrittenScene Nobody() => new("nobody",
        Empty(SceneLight.Dark) with { Things = [Thing(SceneIdKind.Thing, "wheelbarrow", 0, 20, 74, 9)] });

    private static SceneThing Bakkie() =>
        Thing(SceneIdKind.Vehicle, "bakkie", 0, 80, 80, 20) with { Colour = ClothingColour.White };

    private static SceneThing Thing(SceneIdKind kind, string name, double since, double middle, double feet,
        double high) => new(Id(kind), SceneCertainty.Sure, Seen(since), Place(middle, feet, high)) { Name = name };
}
