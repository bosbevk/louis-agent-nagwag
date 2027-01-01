using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Signs;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Signs;

/// <summary>
/// A reader that once can't tell whether anybody is there is no news while the person finder looked and saw nobody.
/// </summary>
public sealed class UnclearOnceTests
{
    private static readonly TimeSpan Between = TimeSpan.FromSeconds(14);

    /// <summary>Each answer here is a whole look, and a line is due after each.</summary>
    private static readonly WakeLimits Limits = WakeLimits.Default with
    {
        NextLookAfter = Between,
        HandsEvery = TimeSpan.Zero,
        StillLookingEvery = TimeSpan.Zero
    };

    /// <summary>Between photos with nobody it is no line, and a second one in a row is.</summary>
    [Test]
    public async Task OneAfterAPhotoWithNobody_IsNoLine()
    {
        await using var rig = new JudgeRig(Limits);
        await StartAsync(rig);

        rig.Follow.Show(FollowRig.TooDark);
        await NextLookAsync(rig, 2);
        Assert.That(rig.Follow.Rig.Signs, Is.Empty);

        await NextLookAsync(rig, 3);
        Assert.That(rig.Follow.Rig.Signs.Select(sign => (sign.Kind, sign.People)),
            Is.EqualTo(new[] { (SignKind.StillLooking, PeopleSeen.CannotTell) }));
    }

    /// <summary>The line stays when the finder gave no answer or saw something faint.</summary>
    [TestCase(true, false)]
    [TestCase(false, true)]
    public async Task WithAnyReasonToDoubt_ItIsToldAtOnce(bool isBroken, bool isFaint)
    {
        await using var rig = new JudgeRig(Limits);
        await StartAsync(rig);

        rig.Finder.Failure = isBroken ? new IOException() : null;
        rig.Finder.CallsForALook = isFaint;
        rig.Follow.Show(FollowRig.TooDark);
        await NextLookAsync(rig, 2);

        Assert.That(rig.Follow.Rig.Signs, Has.Count.EqualTo(1));
    }

    /// <summary>With no photo of nobody before it, it is told as well.</summary>
    [Test]
    public async Task AtTheFirstPhoto_ItIsTold()
    {
        await using var rig = new JudgeRig(Limits);
        rig.Follow.Show(FollowRig.TooDark);

        await StartAsync(rig);

        Assert.That(rig.Follow.Rig.Signs, Has.Count.EqualTo(1));
    }

    /// <summary>
    /// A clearly empty photo after somebody left is no line of doubt, and the next one tells that they are gone.
    /// </summary>
    [Test]
    public async Task AnEmptyPhotoAfterSomebody_IsNoLine_AndThenTheyAreGone()
    {
        await using var rig = new JudgeRig(Limits, JudgeRig.Person);
        rig.Follow.Show(FollowRig.AMan());
        await StartAsync(rig);

        rig.Finder.Boxes = [];
        rig.Follow.Show(FollowRig.Nobody);
        await NextLookAsync(rig, 2);
        Assert.That(rig.Follow.Rig.Signs, Is.Empty);

        await NextLookAsync(rig, 3);
        Assert.That(rig.Follow.Steps[^1], Does.Contain("gone").IgnoreCase);
        Assert.That(rig.Follow.Rig.Signs, Is.Empty);
    }

    /// <summary>The sensors notice something, and the visit's first look.</summary>
    private static Task StartAsync(JudgeRig rig)
    {
        rig.Follow.Rig.Watch.Hear(SensorsNow.Notices);
        rig.Follow.Rig.Move();
        return UntilNextIsSetAsync(rig, 1);
    }

    /// <summary>The next look by itself, to its end.</summary>
    private static Task NextLookAsync(JudgeRig rig, int look)
    {
        rig.Follow.Rig.Clock.Advance(Between);
        return UntilNextIsSetAsync(rig, look);
    }

    /// <summary>Waits until this many looks have ended and set the wait for the next one.</summary>
    private static Task UntilNextIsSetAsync(JudgeRig rig, int looks) => rig.Follow.Rig.UntilAsync(
        () => rig.Follow.Rig.Clock.CountSet(Between) >= looks, $"The wait after look {looks}");
}
