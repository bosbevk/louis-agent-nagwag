using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Waking.Following;
using Nagwag.Packs.Watch.Movements.Waking.Following.News;
using Nagwag.Packs.Watch.Movements.Waking.Taking;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using Nagwag.Packs.Watch.Tests.Movements.Story.Room;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.News;

/// <summary>A packet counts only when it is newer than the last look, and surely about the one person in it.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class PacketLookTests
{
    private const string Man = "man hoodie black none boots ?";

    private readonly PlayedVisit _visit = new();

    /// <summary>An answer that comes after a later look is about before, however long the model took.</summary>
    [TestCase(-1, false)]
    [TestCase(0, false)]
    [TestCase(1, true)]
    public void OnlyWhatIsNewer_Counts(int secondsLater, bool counts)
    {
        _visit.See(Who(Man));

        Assert.That(Make(secondsLater), counts ? Is.Not.Null : Is.Null);
    }

    /// <summary>They keep their number and looks, with what they do and where they are by now.</summary>
    [Test]
    public void TheyKeepTheirNumber_WithWhatIsNewOfThem()
    {
        _visit.See(Who(Man, does: "types"));

        var person = Make(1, new ViewArea(0.8, 0.2, 0.1, 0.5))!.Reading.Persons.Single();

        Assert.That((person.Seen.Like, person.Does, person.Spot, person.IsInABox),
            Is.EqualTo((1, "opens the gate", StorySpot.Right, true)));
    }

    /// <summary>With two people, nobody, or one who is missed, it isn't clear whom the packet is about.</summary>
    [TestCase(2, false)]
    [TestCase(0, false)]
    [TestCase(1, true)]
    public void WhoeverIsNotClear_IsLeftAlone(int people, bool missesOne)
    {
        if (missesOne) _visit.See(Who(Man), Who("woman dress red none shoes ?"));
        var looks = missesOne ? "man hoodie black none boots 1" : Man;
        _visit.See([.. Enumerable.Range(0, people).Select(_ => Who(looks))]);

        Assert.That(Make(1), Is.Null);
    }

    /// <summary>The look of a packet so much later than the visit's last one.</summary>
    private AskedPhoto? Make(int secondsLater, ViewArea? area = null)
    {
        var last = new FollowedLook(_visit.Last, new TurnEnd());
        List<ListedPerson> people =
            [.. _visit.Last.People.Where(one => one.Number is not null)
                .Select(one => new ListedPerson(one.Number!.Value, one.Word, one.Looks))];
        var news = new PacketNews(new EyePhoto(new byte[] { 1 }, ""), _visit.Last.At.AddSeconds(secondsLater),
            "opens the gate", area, Verdict: null);
        return PacketLook.Make(last, news, people, []);
    }
}
