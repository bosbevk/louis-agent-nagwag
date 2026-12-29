using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Noticing.Asking;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Missing;

/// <summary>
/// The line hangs, something moves and is still again before it is back. No answer ever told of it, but the Eye opened
/// an event for it, so a look is owed all the same.
/// </summary>
public sealed class UnheardMovementTests
{
    private static readonly PresenceAnswer No = new(MotionSensor: false, Radar: false);

    /// <summary>
    /// It gets one look as soon as the line is back, and the person hears what came of it. The next hang, in which
    /// nothing moved, gets none.
    /// </summary>
    [Test]
    public async Task AMovementWhileTheLineHung_GetsItsLook_Once()
    {
        await using var rig = new AwakeRig();
        rig.FindNothingNew(PeopleSeen.None);
        var sensors = new NoticeWatch(ListeningLimits.Default, rig.Clock, AwakeRig.Both);
        Hang(rig, sensors);
        rig.Health = AnEyeWithANewEvent();
        Answer(rig, sensors, No);
        await rig.UntilWokenAsync(1);

        Hang(rig, sensors);
        Answer(rig, sensors, No);
        await Task.Delay(TimeSpan.FromMilliseconds(200));

        Assert.That(rig.Calls, Has.Count.EqualTo(1));
        Assert.That(rig.Told.Select(news => news.Why), Is.EqualTo(new NoLook?[] { NoLook.NobodyByThen }));
    }

    /// <summary>A hang with no event of the Eye's in it brings no look, which would only cost money.</summary>
    [Test]
    public async Task AHangInWhichNothingMoved_GetsNone()
    {
        await using var rig = new AwakeRig(opening: AnEyeWithANewEvent());
        var sensors = new NoticeWatch(ListeningLimits.Default, rig.Clock, AwakeRig.Both);
        Hang(rig, sensors);
        Answer(rig, sensors, No);
        await Task.Delay(TimeSpan.FromMilliseconds(200));

        Assert.That(rig.Calls, Is.Empty);
        Assert.That(rig.Told, Is.Empty);
    }

    /// <summary>The Eye says that both sensors are still, and then answers nothing for 20 seconds.</summary>
    private static void Hang(AwakeRig rig, NoticeWatch sensors)
    {
        Answer(rig, sensors, No);
        for (var second = 0; second < 20; second++)
        {
            rig.Clock.Advance(TimeSpan.FromSeconds(1));
            Answer(rig, sensors, PresenceAnswer.Nothing);
        }
    }

    /// <summary>The same Eye, with an event nobody heard of yet.</summary>
    private static HealthRead AnEyeWithANewEvent() =>
        EventPhotosRig.HealthWith(EventPhotosRig.Pretend.Health!.PretendParts, EventPhotosRig.AnEvent());

    /// <summary>Hands on what one answer of the sensors is worth, as the listening does.</summary>
    private static void Answer(AwakeRig rig, NoticeWatch sensors, PresenceAnswer answer)
    {
        foreach (var notice in sensors.Take(answer)) rig.Watch.Hear(notice);
        rig.Watch.Hear(sensors.SensorsNow);
    }
}
