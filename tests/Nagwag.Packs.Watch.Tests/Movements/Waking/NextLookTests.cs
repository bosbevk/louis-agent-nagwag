using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking;

/// <summary>
/// What the last photo showed decides what comes of the next movement: a look at once when it showed nobody, a wait
/// when it showed people, and never a line that is held past its bound.
/// </summary>
public sealed class NextLookTests
{
    /// <summary>
    /// The whole of a visit: a man comes and sits, and is told of once; he leaves; another passes ten seconds after the
    /// look that showed him gone, and is looked at there and then.
    /// </summary>
    [Test]
    public async Task AVisit_IsToldAsItHappened()
    {
        await using var rig = new AwakeRig();
        rig.Model = (_, _) => rig.SayAsync("A man sits at the desk.");
        rig.Move();
        await rig.UntilWokenAsync(1);

        rig.FindNothingNew(PeopleSeen.One);
        rig.MoveAfterSeconds(40);
        // Ten seconds before the look falls due: a movement at that very moment may be heard after it.
        rig.MoveAfterSeconds(70);
        await rig.UntilLookIsSetAsync(seconds: 10);
        rig.Clock.Advance(TimeSpan.FromSeconds(10));
        await rig.UntilWokenAsync(2);

        rig.FindNothingNew(PeopleSeen.None);
        var leaves = rig.MoveAfter(minutes: 5);
        await rig.UntilWokenAsync(3);

        rig.FindNothingNew(PeopleSeen.One);
        var passes = rig.MoveAfterSeconds(10);
        await rig.UntilWokenAsync(4);

        Assert.Multiple(() =>
        {
            Assert.That(rig.Told, Is.EqualTo(new[]
            {
                new AwakeNews(EventPhotosRig.Began, "A man sits at the desk.", Why: null, HasPhoto: true),
                new AwakeNews(passes, Said: null, Why: null, HasPhoto: true, Sees: PeopleSeen.One)
            }));
            Assert.That(rig.Shown.Select(news => news.When), Is.EqualTo(new[] { leaves }));
        });
    }

    /// <summary>
    /// The clock can bring a look before the movement of that same moment is heard. Whoever sat down then and left is
    /// told of once, in a line that names when they were first and last noticed.
    /// </summary>
    [Test]
    public async Task AMovementHeardAfterTheLookOfItsMoment_IsToldOfWithTheNext()
    {
        await using var rig = new AwakeRig();
        rig.Move();
        await rig.UntilWokenAsync(1);
        rig.FindNothingNew(PeopleSeen.One);
        rig.MoveAfterSeconds(40);
        await rig.UntilLookIsSetAsync(seconds: 80);
        rig.Clock.Advance(TimeSpan.FromSeconds(80));
        await rig.UntilWokenAsync(2);

        rig.FindNothingNew(PeopleSeen.None);
        var sits = rig.Move();
        // The next look comes a minute early, before the line of this movement has to be shown.
        await rig.UntilLookIsSetAsync(seconds: 240);
        var leaves = rig.MoveAfterSeconds(210);
        await rig.UntilLookIsSetAsync(seconds: 30);
        rig.Clock.Advance(TimeSpan.FromSeconds(30));
        await rig.UntilWokenAsync(3);

        Assert.Multiple(() =>
        {
            Assert.That(rig.Told, Has.Count.EqualTo(1));
            Assert.That(rig.Shown.Select(news => (news.When, news.LastAt, news.Times)),
                Is.EqualTo(new[] { (sits, (DateTimeOffset?)leaves, 2) }));
        });
    }

    /// <summary>Whoever moves ten seconds after a photo of nobody, or of who knows what, waits for no look.</summary>
    [TestCase(PeopleSeen.None)]
    [TestCase(PeopleSeen.CannotTell)]
    public async Task AfterAPhotoOfNobody_TheNextMovementIsLookedAtAtOnce(PeopleSeen people)
    {
        await using var rig = new AwakeRig();
        rig.Model = (_, _) => rig.SayAsync("I see nobody in the picture.", people: people);
        rig.Move();
        await rig.UntilWokenAsync(1);
        var next = rig.MoveAfterSeconds(10);
        await rig.UntilWokenAsync(2);

        Assert.That(rig.Calls[1].Moved.Single().At, Is.EqualTo(next));
    }

    /// <summary>
    /// Somebody who crosses between two looks, the first of which showed a man, is told of when the second shows
    /// nobody, with the time they crossed.
    /// </summary>
    [Test]
    public async Task SomebodyBetweenTwoLooks_IsToldOf_WithTheirOwnTime()
    {
        await using var rig = new AwakeRig();
        rig.Move();
        await rig.UntilWokenAsync(1);
        rig.FindNothingNew(PeopleSeen.None);
        var crossed = rig.MoveAfterSeconds(10);
        await rig.UntilAsync(() => rig.Clock.CountSet(TimeSpan.FromSeconds(110)) > 0, "The wait for the next look");
        var early = (rig.Calls.Count, rig.Shown.Count);
        rig.Clock.Advance(TimeSpan.FromSeconds(110));
        await rig.UntilWokenAsync(2);

        Assert.That((early, string.Join(",", rig.Shown.Select(news => news.When))),
            Is.EqualTo(((1, 0), $"{crossed}")));
    }

    /// <summary>Whatever the settings say, a line is held for five minutes at most, and is shown once.</summary>
    [Test]
    public async Task ALine_IsHeldForFiveMinutesAtMost()
    {
        var limits = WakeLimits.Default with
        {
            LookAgainAfter = TimeSpan.FromMinutes(10),
            ThenEvery = TimeSpan.FromMinutes(30),
            VisitOverAfter = TimeSpan.FromMinutes(30)
        };
        await using var rig = new AwakeRig(limits);
        rig.Move();
        await rig.UntilWokenAsync(1);
        var held = rig.MoveAfterSeconds(10);
        rig.Clock.Advance(WakeLimits.MostHeld - TimeSpan.FromSeconds(1));
        var before = rig.Shown.Count;
        rig.Clock.Advance(TimeSpan.FromSeconds(1));
        var shown = rig.Shown.Select(news => news.When).ToList();
        rig.FindNothingNew(PeopleSeen.None);
        rig.Clock.Advance(TimeSpan.FromMinutes(5));
        await rig.UntilWokenAsync(2);

        Assert.That((before, string.Join(",", shown), rig.Shown.Count), Is.EqualTo((0, $"{held}", 1)));
    }

    /// <summary>A line that was held later than one a look dropped still has its whole five minutes.</summary>
    [Test]
    public async Task ALineHeldDuringALook_HasItsOwnFiveMinutes()
    {
        var limits = WakeLimits.Default with { ThenEvery = TimeSpan.FromMinutes(30) };
        await using var rig = new AwakeRig(limits);
        rig.Move();
        await rig.UntilWokenAsync(1);
        DateTimeOffset during = default;
        rig.Model = async (_, _) =>
        {
            during = rig.MoveAfterSeconds(10);
            await rig.SayAsync("He still sits there.");
        };
        rig.MoveAfterSeconds(20);
        rig.Clock.Advance(TimeSpan.FromSeconds(100));
        await rig.UntilWokenAsync(2);
        rig.Clock.Advance(WakeLimits.MostHeld - TimeSpan.FromSeconds(1));
        var before = rig.Shown.Count;
        rig.Clock.Advance(TimeSpan.FromSeconds(1));

        Assert.That((before, string.Join(",", rig.Shown.Select(news => news.When))), Is.EqualTo((0, $"{during}")));
    }

    /// <summary>In quiet what was held is gone, and its five minutes bring nothing back.</summary>
    [Test]
    public async Task ALineThatQuietDropped_IsNotShownWhenItsTimeIsOver()
    {
        await using var rig = new AwakeRig();
        rig.Move();
        await rig.UntilWokenAsync(1);
        rig.MoveAfterSeconds(10);
        rig.Watch.SetQuiet(true);
        rig.Watch.SetQuiet(false);
        rig.Clock.Advance(WakeLimits.MostHeld);

        Assert.That(rig.Shown, Is.Empty);
    }
}
