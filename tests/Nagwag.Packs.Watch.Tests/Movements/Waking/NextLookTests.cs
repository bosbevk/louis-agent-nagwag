using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Telling;
using Nagwag.Packs.Watch.Telling.Kinds;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking;

/// <summary>
/// What comes of one look after another: each is told only as far as it is news, and a movement's line is never held
/// past its bound.
/// </summary>
public sealed class NextLookTests
{
    /// <summary>
    /// Whoever came in quiet and stays is looked at once quiet is over, also when the next look by itself would wait.
    /// With nothing noticed any more, nobody is woken.
    /// </summary>
    [TestCase(true, 1)]
    [TestCase(false, 0)]
    public async Task WhoeverCameInQuietAndStays_IsLookedAtOnceItIsOver(bool stays, int looks)
    {
        await using var rig = new AwakeRig(WakeLimits.Default with { NextLookAfter = TimeSpan.FromMinutes(5) });
        rig.Watch.SetQuiet(true);
        rig.Watch.Hear(stays ? SensorsNow.Notices : SensorsNow.Nothing);
        rig.Move();
        await Task.Delay(TimeSpan.FromMilliseconds(100));
        var inQuiet = rig.Calls.Count;
        rig.Watch.SetQuiet(false);
        if (looks > 0) await rig.UntilWokenAsync(looks);
        else await Task.Delay(TimeSpan.FromMilliseconds(100));

        Assert.That((inQuiet, rig.Calls.Count), Is.EqualTo((0, looks)));
    }

    /// <summary>
    /// The whole of a visit: a man comes and sits, and is told of once; he leaves; another passes ten seconds after the
    /// look that showed him gone, and is told of.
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
                new AwakeNews(EventPhotosRig.Began, "A man sits at the desk.", Why: null, HasPhoto: true)
                {
                    Asks = true
                },
                new AwakeNews(passes, Said: null, Why: null, HasPhoto: true, Sees: PeopleSeen.One)
            }));
            Assert.That(rig.Shown.Select(news => news.When), Is.EqualTo(new[] { leaves }));
        });
    }

    /// <summary>
    /// Somebody who crosses while a photo is looked at is told of when the next one shows nobody, with the time they
    /// crossed.
    /// </summary>
    [Test]
    public async Task SomebodyBetweenTwoLooks_IsToldOf_WithTheirOwnTime()
    {
        await using var rig = new AwakeRig();
        DateTimeOffset crossed = default;
        rig.Model = async (_, _) =>
        {
            crossed = rig.MoveAfterSeconds(9);
            rig.FindNothingNew(PeopleSeen.None);
            await rig.SayAsync("A man sits at the desk.");
        };
        rig.Move();
        await rig.UntilWokenAsync(2);

        Assert.That(string.Join(",", rig.Shown.Select(news => news.When)), Is.EqualTo($"{crossed}"));
    }

    /// <summary>Whatever keeps a look waiting, a line is held for ten seconds at most, and shown once.</summary>
    [Test]
    public async Task ALine_IsHeldForTenSecondsAtMost()
    {
        await using var rig = new AwakeRig();
        var held = rig.Clock.GetUtcNow();
        rig.Lines.Tell(new News(EyeNews.MotionNoticed, held));
        rig.Clock.Advance(WakeLimits.MostHeld - TimeSpan.FromSeconds(1));
        var before = rig.Shown.Count;
        rig.Clock.Advance(TimeSpan.FromSeconds(1));

        Assert.That((before, string.Join(",", rig.Shown.Select(news => news.When))), Is.EqualTo((0, $"{held}")));
    }

    /// <summary>In quiet what was held is gone, and the end of its time brings nothing back.</summary>
    [Test]
    public async Task ALineThatQuietDropped_IsNotShownWhenItsTimeIsOver()
    {
        await using var rig = new AwakeRig();
        rig.Lines.Tell(new News(EyeNews.MotionNoticed, rig.Clock.GetUtcNow()));
        rig.Watch.SetQuiet(true);
        rig.Watch.SetQuiet(false);
        rig.Clock.Advance(WakeLimits.MostHeld);

        Assert.That(rig.Shown, Is.Empty);
    }
}
