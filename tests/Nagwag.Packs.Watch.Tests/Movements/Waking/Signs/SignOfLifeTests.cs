using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Signs;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Reading.First;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Signs;

/// <summary>
/// While the sensors fire and the looks find nothing new, the person sees now and then that the watching goes on.
/// </summary>
public sealed class SignOfLifeTests
{
    private static readonly TimeSpan Between = TimeSpan.FromSeconds(14);

    /// <summary>Each answer here is a whole look, so no hands are asked about.</summary>
    private static readonly WakeLimits Limits = WakeLimits.Default with
    {
        NextLookAfter = Between,
        HandsEvery = TimeSpan.Zero
    };

    /// <summary>Looks with nothing new give at most one line in 15 seconds, so one at every other of them.</summary>
    [Test]
    public async Task LooksWithNothingNew_GiveALineEvery15Seconds()
    {
        await using var rig = new AwakeRig(Limits);
        rig.FindNothingNew(PeopleSeen.None);
        await StartAsync(rig);
        var seen = new List<int> { rig.Signs.Count };
        for (var look = 2; look <= 5; look++)
        {
            await NextLookAsync(rig, look);
            seen.Add(rig.Signs.Count);
        }

        // The looks end 0, 14, 28, 42 and 56 s after the first.
        Assert.That(seen, Is.EqualTo(new[] { 1, 1, 2, 2, 3 }));
    }

    /// <summary>A line about something new starts the wait anew, and its own look gets no second line.</summary>
    [Test]
    public async Task SomethingNew_StartsTheWaitAnew()
    {
        await using var rig = new AwakeRig(Limits);
        await StartAsync(rig);
        rig.FindNothingNew(PeopleSeen.One);
        var seen = new List<int> { rig.Signs.Count };
        for (var look = 2; look <= 3; look++)
        {
            await NextLookAsync(rig, look);
            seen.Add(rig.Signs.Count);
        }

        // The looks end 0, 14 and 28 s after the line about the man.
        Assert.That(seen, Is.EqualTo(new[] { 0, 0, 1 }));
    }

    /// <summary>Quiet silences the line of sensors that go quiet too.</summary>
    [Test]
    public async Task Quiet_SilencesThem()
    {
        await using var rig = new AwakeRig(Limits);
        await StartAsync(rig);
        rig.Watch.SetQuiet(true);
        rig.Watch.Hear(SensorsNow.Nothing);
        rig.Watch.SetQuiet(false);
        rig.Watch.Hear(SensorsNow.Nothing);

        Assert.That(rig.Signs, Is.Empty);
    }

    /// <summary>Sensors that go quiet after a look are told of once, with whom the last photo showed.</summary>
    [Test]
    public async Task SensorsGoingQuiet_AreToldOfOnce([Values(PeopleSeen.One, PeopleSeen.None)] PeopleSeen last)
    {
        await using var rig = new AwakeRig(Limits);
        rig.Model = (_, _) => rig.SayAsync("A man sits at the desk.", people: last);
        await StartAsync(rig);

        rig.Watch.Hear(SensorsNow.Nothing);
        rig.Watch.Hear(SensorsNow.Nothing);

        Assert.That(rig.Signs.Select(sign => (sign.Kind, sign.People)),
            Is.EqualTo(new[] { (SignKind.SensorsQuiet, last) }));
    }

    /// <summary>A sensor that can't be heard is no quiet.</summary>
    [Test]
    public async Task ASensorThatIsOut_IsNoQuiet()
    {
        await using var rig = new AwakeRig(Limits);
        await StartAsync(rig);

        rig.Watch.Hear(SensorsNow.PartlyOut);
        rig.Watch.Hear(SensorsNow.Out);

        Assert.That(rig.Signs, Is.Empty);
    }

    /// <summary>A look that failed has words of its own, and no line of these follows it.</summary>
    [Test]
    public async Task AFailedLook_Wins()
    {
        await using var rig = new AwakeRig(Limits);
        rig.Model = (_, _) => throw new InvalidOperationException();
        rig.Watch.Hear(SensorsNow.Notices);
        rig.Move();
        await rig.UntilLookIsSetAsync(10);

        rig.Watch.Hear(SensorsNow.Nothing);

        Assert.That(rig.Signs, Is.Empty);
    }

    /// <summary>Everybody in the photo is named by their number, with the side of the picture they are on.</summary>
    [Test]
    public async Task Everybody_IsNamedWithTheirPlace()
    {
        await using var rig = new AwakeRig(Limits);
        SeenPerson[] people = [APerson(1, PersonWord.Man), APerson(2, PersonWord.Woman)];
        var marks = new LabelledMarks([AMark(0, left: 0.05), AMark(1, left: 0.75)]);
        rig.Model = async (_, _) =>
        {
            rig.Turn.NoteNames(people, CancellationToken.None);
            rig.Turn.NoteMarks(marks, CancellationToken.None);
            await rig.SayAsync("Two people.", people: PeopleSeen.MoreThanOne);
        };
        await StartAsync(rig);

        rig.Watch.Hear(SensorsNow.Nothing);

        Assert.That(rig.Signs.Single().Who, Is.EqualTo(new[]
        {
            new PersonInSight(people[0], FirstPlace.Left), new PersonInSight(people[1], FirstPlace.Right)
        }));
    }

    /// <summary>A landmark comes from this photo even when the last one knew more.</summary>
    [TestCase("types at the desk", "at the desk")]
    [TestCase("looks at the desk", null)]
    [TestCase("uses a keyboard", null)]
    public async Task APlaceComesFromTheSamePhoto(string does, string? landmark)
    {
        await using var visit = new FollowRig(most: Limits, givesPlaces: true);
        visit.Show(FollowRig.AMan(does: "sits by the door"));
        await StartAsync(visit.Rig);
        visit.Show(FollowRig.AMan(does: does, like: 1));
        await NextLookAsync(visit.Rig, 2);

        visit.Rig.Clock.Advance(TimeSpan.FromSeconds(1));
        visit.Rig.Watch.Hear(SensorsNow.Nothing);
        await visit.Rig.UntilAsync(() => visit.Rig.Signs.Count > 0, "The line");

        var seen = visit.Rig.Signs.Single(sign => sign.Kind is SignKind.StillThere).Who.Single();
        Assert.That((seen.Place, seen.Landmark), Is.EqualTo((FirstPlace.Left, landmark)));
    }

    private static SeenPerson APerson(int number, PersonWord word) =>
        new(number, word, new PersonLooks(default, default, default, default, default), IsAgain: false);

    private static LabelledMark AMark(int person, double left) => new(
        new PhotoMark(new ViewArea(left, 0.2, 0.2, 0.5), MarkKind.Person, "", "", person), "somebody");

    /// <summary>Sensors that notice something, and the first look of a visit.</summary>
    private static async Task StartAsync(AwakeRig rig)
    {
        rig.Watch.Hear(SensorsNow.Notices);
        rig.Move();
        await UntilNextIsSetAsync(rig, 1);
    }

    /// <summary>The next look by itself, to its end.</summary>
    private static async Task NextLookAsync(AwakeRig rig, int look)
    {
        rig.Clock.Advance(Between);
        await UntilNextIsSetAsync(rig, look);
    }

    /// <summary>Waits until this many looks have ended and set the wait for the next one.</summary>
    private static Task UntilNextIsSetAsync(AwakeRig rig, int looks) => rig.UntilAsync(
        () => rig.Clock.CountSet(Between) >= looks, $"The wait after look {looks}");
}
