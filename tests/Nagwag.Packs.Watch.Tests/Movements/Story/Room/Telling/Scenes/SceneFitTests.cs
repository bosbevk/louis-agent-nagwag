using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room.Telling.Scenes;

/// <summary>A scene stays short, and what goes for want of room is never somebody who is there.</summary>
public sealed class SceneFitTests
{
    /// <summary>
    /// After five hours with a look every ten seconds, people who came and went and things all over, the text is within
    /// its limit. The three who are there have every field, and what is new and not known is there too.
    /// </summary>
    [Test]
    public void AfterHoursOfLooks_WhoIsThereIsStillInIt()
    {
        const int looks = 5 * 360;
        var now = looks * 10;
        var went = Enumerable.Range(4, 26).Select(number => Yard.Person(number) with
        {
            Seen = Yard.Seen(number, 600, number % 2 == 0 ? ScenePresence.SeenLeaving : ScenePresence.MayBeHidden)
        });
        var evening = Yard.Evening();
        var ids = new SceneIds();
        var scene = evening with
        {
            Now = Yard.At(now),
            People = [evening.People[0], Yard.Person(2), Yard.Person(3, SceneCertainty.Maybe), .. went],
            Things =
            [
                .. Enumerable.Range(0, 30).Select(_ => evening.Things[1] with { Id = ids.Take(SceneIdKind.Thing) })
            ],
            Happened = [.. Enumerable.Range(0, looks).Select(look =>
                new SceneHappening(Yard.At(look * 10), null, "walks up and down", SceneSource.LookingAgent))],
            Moved =
            [
                // Up and down, with a minute out of sight in the middle.
                new SceneMove(new SceneId(SceneIdKind.Person, 1),
                [
                    .. Enumerable.Range(0, looks).Select(look =>
                        Yard.Point(look * 10 + (look > 900 ? 60 : 0), look % 2 == 0 ? 30 : 60))
                ])
            ],
            News = [.. Enumerable.Range(4, 26).Select(number =>
                new SceneNews(Yard.At(number), new SceneId(SceneIdKind.Person, number)))]
        };

        var forms = Yard.Write(scene);

        Assert.That(forms[0].Length, Is.LessThanOrEqualTo(SceneLimits.Default.TextLetters));
        Assert.That(forms[0].Split('\n').Where(line => line.Contains(". Holds: ")).Take(3).Select(line => line[..3]),
            Is.EqualTo(new[] { "P1:", "P2:", "P3:" }));
        Assert.That(forms[0], Does.Contain("NEW: 18 before, 18:20:22 P22, ")
            .And.Contain("NOT KNOWN: if P3 is really there"));
        Assert.That(forms[0], Does.Contain("2 people, maybe 1 more."));
        Assert.That(forms[0], Does.Contain("THINGS\nno room to tell\n"));
        foreach (var form in forms)
        {
            Assert.That(form, Does.Contain("30 of the things, 1798 of the happenings, "));
            Assert.That(form, Does.Contain("maybe somebody else"), "the newest doubt stays");
            Assert.That(form, Does.Contain(" of the sentences on how they moved"));
        }

        Assert.That(forms[1].Length + forms[2].Length, Is.LessThan(5 * SceneLimits.Default.TextLetters));
    }

    /// <summary>
    /// In a crowd whoever has no room for their fields keeps their id and certainty, the sure ones last.
    /// </summary>
    [Test]
    public void InACrowd_EverybodyKeepsTheirId()
    {
        var crowd = Enumerable.Range(1, 30).Select(number =>
            Yard.Person(number, number % 3 == 0 ? SceneCertainty.Maybe : SceneCertainty.Sure)).ToList();

        var forms = Yard.Write(new Scene(Yard.At(40), Yard.Background) { People = crowd });

        Assert.That(forms[0].Length, Is.LessThanOrEqualTo(SceneLimits.Default.TextLetters));
        Assert.That(forms[0].Split('\n').Count(line => line.Contains(". Holds: ")), Is.GreaterThanOrEqualTo(6));
        Assert.That(forms[0], Does.Contain("20 people, maybe 10 more").And.Contain("\nP1: sure, "));
        foreach (var form in forms)
            Assert.That(crowd.Where(one => !HasId(form, one.Id.Tell())), Is.Empty);

        // P1 stands in P10 too, so the letter after it counts.
        static bool HasId(string form, string id) => form.Split(id).Skip(1).Any(rest => !char.IsAsciiDigit(rest[0]));
    }
}
