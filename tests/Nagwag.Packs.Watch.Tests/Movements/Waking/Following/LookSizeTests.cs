using System.Net;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing.State;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following;

/// <summary>
/// Which looks go to the reader at a smaller size, when one is set: never the one that begins a visit, nor one after a
/// photo that shows fewer people than before, and not for longer than a while.
/// </summary>
public sealed class LookSizeTests
{
    private const int Small = 640;
    private const string Gone = "Man 1 is no longer seen, and wasn't seen leaving.";
    private const string TooDark =
        """{"people":null,"writing_to_you":false,"persons":[],"others":[],"changed":"","cannot_see":"it is dark"}""";

    /// <summary>
    /// While somebody stays the looks are small, but for the first. One without him is followed at once by one at full
    /// size, and only then he is gone. While nobody is seen and the sensors still notice, it stays at full size.
    /// </summary>
    [Test]
    public async Task ASmallLookThatMissesSomebody_IsFollowedByAFullOne()
    {
        await using var visit = new FollowRig(lookSide: Small);

        var full = await FollowAsync(visit, FollowRig.AMan(), FollowRig.AMan(like: 1), FollowRig.AMan(like: 1),
            FollowRig.Nobody, FollowRig.Nobody, FollowRig.Nobody);

        Assert.That(full, Is.EqualTo((bool[])[true, false, false, false, true, true]));
        Assert.That(visit.Steps.Count(told => told == Gone), Is.EqualTo(1));
    }

    /// <summary>The same when the small photo couldn't be made out, or showed one of two.</summary>
    [TestCase(TooDark)]
    [TestCase(null)]
    public async Task ASmallLookThatShowsLess_IsFollowedByAFullOne(string? less)
    {
        await using var visit = new FollowRig(lookSide: Small);

        var full = await FollowAsync(visit, FollowRig.TwoPeople(), FollowRig.TwoPeople(1, 2),
            less ?? FollowRig.AMan(like: 1), FollowRig.TwoPeople(1, 2), FollowRig.TwoPeople(1, 2));

        Assert.That(full, Is.EqualTo((bool[])[true, false, false, true, false]));
        Assert.That(visit.Rig.Told, Has.Count.EqualTo(1), "nobody is gone");
    }

    /// <summary>With no size set, each look goes out as it was taken.</summary>
    [Test]
    public async Task WithNoSizeSet_EachLookIsFull()
    {
        await using var visit = new FollowRig(realPhoto: true);

        var full = await FollowAsync(visit, FollowRig.AMan(), FollowRig.AMan(like: 1), FollowRig.Nobody);

        Assert.That(full, Has.All.True);
    }

    /// <summary>However well the small looks go, one is at full size every so often.</summary>
    [Test]
    public async Task NowAndThen_ALookIsFull()
    {
        await using var visit = new FollowRig(lookSide: Small);
        visit.Show(FollowRig.AMan());
        await visit.LookAsync();
        visit.Show(FollowRig.AMan(like: 1));
        await visit.LookAsync();
        visit.Rig.Clock.Advance(visit.Rig.Limits.FullLookEvery);
        await visit.LookAsync();
        await visit.LookAsync();

        Assert.That(visit.AskedInFull(Small), Is.EqualTo((bool[])[true, false, true, false]));
    }

    /// <summary>
    /// A reader that can't manage the full size in its time isn't asked for it over and over, or nobody would be seen.
    /// </summary>
    [Test]
    public async Task AfterAFullLookThatFailed_TheNextIsSmall()
    {
        await using var visit = new FollowRig(lookSide: Small);
        visit.Fail(new HttpRequestException(null, null, HttpStatusCode.InternalServerError));
        visit.Rig.Move();
        await visit.Rig.UntilToldAsync(1);
        visit.Show(FollowRig.AMan());
        await visit.LookAsync();

        Assert.That(visit.AskedInFull(Small), Is.EqualTo((bool[])[true, false]));
        Assert.That(visit.Rig.Told[0].Why, Is.EqualTo(NoLook.NotRead));
    }

    /// <summary>
    /// He goes in the last movement there is. The look for it misses him, so one more follows by itself, and no other
    /// after that, also when the photo of that one can't be made out.
    /// </summary>
    [TestCase(FollowRig.Nobody, SensorsNow.PartlyOut, true)]
    [TestCase(TooDark, SensorsNow.PartlyOut, false)]
    [TestCase(TooDark, SensorsNow.Nothing, true)]
    public async Task WhoIsMissedInTheLastMovement_IsLookedForOnceMore(string second, object sensors, bool isGone)
    {
        await using var visit = new FollowRig();
        visit.Rig.Watch.Hear(SensorsNow.PartlyOut);
        visit.Show(FollowRig.AMan());
        await visit.LookAsync();
        visit.ShowInTurn(() => Task.FromResult(FollowRig.Nobody), () =>
        {
            visit.Rig.Watch.Hear((SensorsNow)sensors);
            return Task.FromResult(second);
        });
        visit.Rig.MoveAfterSeconds(3);
        await visit.UntilEndedAsync("nothing new", 3);
        visit.Rig.Clock.Advance(TimeSpan.FromMinutes(1));

        Assert.That((visit.Reader.Asks.Count, visit.Steps.Contains(Gone)), Is.EqualTo((3, isGone)));
    }

    /// <summary>
    /// Follows a visit in which the sensors go on noticing, and says of each look whether it was at full size.
    /// </summary>
    private static async Task<IReadOnlyList<bool>> FollowAsync(FollowRig visit, params string[] readings)
    {
        visit.Rig.Watch.Hear(SensorsNow.Notices);
        visit.ShowInTurn([.. readings.Select(reading => (Func<Task<string>>)(() => Task.FromResult(reading)))]);
        visit.Rig.Move();
        // One more is asked once the last of them has ended, and never answered.
        await visit.Rig.UntilAsync(() => visit.Reader.Asks.Count > readings.Length, "The look after the last");
        return [.. visit.AskedInFull(Small).Take(readings.Length)];
    }
}
