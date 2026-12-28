using Microsoft.Extensions.Time.Testing;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Movements.Looking;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Telling;
using Nagwag.Packs.Watch.Telling.Kinds;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking;

/// <summary>
/// Somebody noticed always reaches the person, by the sensors' own line or by the woken AI's: the sensors' line goes to
/// the log alone while the AI looks after what moved, and is shown whenever it can't.
/// </summary>
public sealed class SensorLineTests
{
    /// <summary>It looked, whether or not it found something to tell.</summary>
    [TestCase(Finding.SomethingNew)]
    [TestCase(Finding.NothingNew)]
    public async Task WhatItLookedAt_HasNoLineOfTheSensors(Finding finding)
    {
        await using var rig = new AwakeRig();
        rig.Model = (_, _) => rig.SayAsync("A man sits at the desk.", finding);

        rig.Move();
        await rig.UntilWokenAsync(1);

        Assert.That(rig.Shown, Is.Empty);
    }

    /// <summary>A movement in a visit it looks after waits for its turn, and gets no line of the sensors.</summary>
    [Test]
    public async Task AMovementInAVisitItLooksAfter_GoesToTheLogAlone()
    {
        await using var rig = new AwakeRig();
        rig.Move();
        await rig.UntilWokenAsync(1);
        rig.Clock.Advance(TimeSpan.FromSeconds(30));
        rig.Move();
        rig.Clock.Advance(rig.Limits.LookAgainAfter);
        await rig.UntilWokenAsync(2);

        Assert.That(rig.Shown, Is.Empty);
    }

    /// <summary>The line is shown, and until a photo is seen again each later one is shown as it comes.</summary>
    [TestCase(NoLook.EyeAway)]
    [TestCase(NoLook.CameraBusy)]
    [TestCase(NoLook.Refused)]
    [TestCase(NoLook.NoPhoto)]
    [TestCase(NoLook.NotRead)]
    public async Task APhotoThatDidntCome_ShowsTheSensorsLine_AndTheNextOneAtOnce(NoLook why)
    {
        await using var rig = new AwakeRig();
        rig.Model = (_, _) =>
        {
            rig.Turn.NoteTrouble(why);
            return Task.CompletedTask;
        };
        var first = rig.Move();
        await rig.UntilToldAsync(1);
        var second = rig.Move();

        Assert.That(rig.Shown.Select(news => news.When), Is.EqualTo(new[] { first, second }));
    }

    /// <summary>Each other thing that keeps the AI from looking.</summary>
    [TestCase("the AI fails")]
    [TestCase("the AI never ends its turn")]
    [TestCase("a person who stays busy")]
    [TestCase("a real camera")]
    [TestCase("an Eye nobody can read")]
    [TestCase("no picture may go to the model")]
    public async Task WhereNobodyCanLook_TheSensorsLineIsShown(string why)
    {
        await using var rig = new AwakeRig(canLook: why != "no picture may go to the model");
        if (why == "the AI fails") rig.Model = (_, _) => throw new InvalidOperationException();
        if (why is "the AI never ends its turn" or "no picture may go to the model")
            rig.Model = (_, _) => Task.CompletedTask;
        if (why == "a person who stays busy") rig.Person = _ => Task.FromResult(false);

        if (why == "a real camera")
        {
            rig.Health = EventPhotosRig.HealthWith([], EventPhotosRig.AnEvent());
            rig.MoveWithNoNewEvent();
        }
        else if (why == "an Eye nobody can read")
        {
            rig.Health = HealthRead.Unread(new TimeoutException());
            rig.MoveWithNoNewEvent();
        }
        else rig.Move();

        await rig.UntilAsync(() => rig.Shown.Count == 1, $"The sensors' line with {why}");
    }

    /// <summary>A turn waits for a busy person, and the sensors' line doesn't wait with it.</summary>
    [Test]
    public async Task APersonBusyForNow_HasTheSensorsLine_BeforeAnybodyLooks()
    {
        await using var rig = new AwakeRig();
        var room = new TaskCompletionSource<bool>();
        rig.Person = _ => room.Task;

        rig.Move();
        await rig.UntilAsync(() => rig.Shown.Count == 1, "The sensors' line");

        Assert.That(rig.Calls, Is.Empty);
        room.SetResult(true);
    }

    /// <summary>A full hour is said once in a visit, so each later movement needs the sensors' line.</summary>
    [Test]
    public async Task AFullHour_ShowsTheSensorsLine_EachTime()
    {
        var looks = LookLimits.Default with { MostAnHour = 1, KeptForNewVisits = 0 };
        await using var rig = new AwakeRig(WakeLimits.Default with { Looks = looks });
        rig.Move();
        await rig.UntilWokenAsync(1);
        var second = rig.MoveAfter(minutes: 3);
        await rig.UntilToldAsync(2);
        var third = rig.MoveAfter(minutes: 1);

        await rig.UntilAsync(() => rig.Shown.Count == 2, "Both lines");
        Assert.That(rig.Shown.Select(news => news.When), Is.EqualTo(new[] { second, third }));
    }

    /// <summary>Quiet drops the line, as it drops what waits to be said, and lifting it brings nothing back.</summary>
    [Test]
    public async Task AMovementInQuiet_IsNotShownLater()
    {
        await using var rig = new AwakeRig();
        rig.Move();
        await rig.UntilWokenAsync(1);
        rig.Clock.Advance(TimeSpan.FromSeconds(30));
        rig.Move();
        rig.Watch.SetQuiet(true);
        rig.Watch.SetQuiet(false);
        rig.Lines.GiveUp();

        Assert.That(rig.Shown, Is.Empty);
    }

    /// <summary>A visit that ends before a movement's turn came leaves its line to be shown.</summary>
    [Test]
    public void AVisitThatEndsBeforeItsTurn_IsToldOf()
    {
        var clock = new FakeTimeProvider();
        var missed = 0;
        var visit = new VisitBook(WakeLimits.Default, AwakeRig.Both, clock, () => missed++);
        visit.Hear(new Notice.Movement(clock.GetUtcNow(), NoticingSensors.Radar));

        clock.Advance(WakeLimits.Default.VisitOverAfter);

        Assert.That((visit.UntilDue(), missed), Is.EqualTo(((TimeSpan?)null, 1)));
    }

    /// <summary>News of what can't be heard is never held.</summary>
    [Test]
    public async Task ThatASensorOrTheEyeCantBeHeard_IsAlwaysShown()
    {
        await using var rig = new AwakeRig();
        rig.Move();
        await rig.UntilWokenAsync(1);

        rig.Lines.Tell(new News(EyeNews.RadarLost, rig.Clock.GetUtcNow()));
        rig.Lines.Tell(new News(EyeNews.EyeLost, rig.Clock.GetUtcNow()));

        Assert.That(rig.Shown.Select(news => news.Kind), Is.EqualTo(new[] { EyeNews.RadarLost, EyeNews.EyeLost }));
    }
}
