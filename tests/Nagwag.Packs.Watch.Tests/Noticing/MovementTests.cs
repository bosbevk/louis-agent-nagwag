using Nagwag.Packs.Watch.Noticing;

namespace Nagwag.Packs.Watch.Tests.Noticing;

/// <summary>When a yes of the motion sensor is a movement of its own, and which time it gets.</summary>
[TestFixture]
public sealed class MovementTests
{
    /// <summary>The sensor says yes for a few asks to one movement, so only the first of them counts.</summary>
    [Test]
    public async Task OneMovement_ReadAsYesThreeTimes_IsOneNoticeWithItsTime()
    {
        await using var rig = new ListeningRig(now => now is >= 1 and <= 3 ? Reply.Yes : Reply.No);

        rig.Pass(4);

        Notice[] one = [new Notice.Movement(ListeningRig.At(1), NoticingSensors.MotionSensor)];
        Assert.That(rig.Told, Is.EqualTo(one));
    }

    /// <summary>Once the sensor was quiet, the next yes is a new movement.</summary>
    [Test]
    public async Task TwoMovements_WithANoBetween_AreTwo()
    {
        await using var rig = new ListeningRig(now => now is 1 or 3 ? Reply.Yes : Reply.No);

        rig.Pass(4);

        Notice[] two =
        [
            new Notice.Movement(ListeningRig.At(1), NoticingSensors.MotionSensor),
            new Notice.Movement(ListeningRig.At(3), NoticingSensors.MotionSensor)
        ];
        Assert.That(rig.Told, Is.EqualTo(two));
    }

    /// <summary>Nothing is known before the first answer, so a yes there is a movement.</summary>
    [Test]
    public async Task AYesAtTheStart_IsAMovement()
    {
        await using var rig = new ListeningRig(_ => Reply.Yes);

        rig.Pass(3);

        Notice[] one = [new Notice.Movement(ListeningRig.At(0), NoticingSensors.MotionSensor)];
        Assert.That(rig.Told, Is.EqualTo(one));
    }

    /// <summary>An ask with no reading is neither yes nor no, so the yes before it and the one after are one.</summary>
    [Test]
    public async Task NoReadingBetweenTwoYeses_IsOneMovement()
    {
        await using var rig = new ListeningRig(now => now is 2 ? Reply.Nothing : Reply.Yes);

        rig.Pass(4);

        Notice[] one = [new Notice.Movement(ListeningRig.At(0), NoticingSensors.MotionSensor)];
        Assert.That(rig.Told, Is.EqualTo(one));
    }

    /// <summary>
    /// A last answer counts until five seconds went by without a new one, whatever kept it away. After that nobody
    /// knows what happened between, so a yes is a new movement.
    /// </summary>
    [TestCase(4.9, false)]
    [TestCase(5, true)]
    public async Task AYesAfterAStretchWithoutReadings_IsNew_OnceTheLastAnswerIsTooOld(double comes, bool isNew)
    {
        // The Eye refuses until the ask at 4, whose yes comes at the time that is tried.
        await using var rig = new ListeningRig(now => now switch
        {
            0 => Reply.Yes,
            < 4 => Reply.Refused,
            4 => Reply.Yes.Late(comes - 4),
            _ => Reply.Yes
        });

        rig.Pass(6);

        var first = new Notice.Movement(ListeningRig.At(0), NoticingSensors.MotionSensor);
        Assert.That(rig.Told, Does.Contain(first));
        Assert.That(rig.Told.Contains(first with { At = ListeningRig.At(comes) }), Is.EqualTo(isNew));
    }

    /// <summary>
    /// An ask that meets the Eye as it changes its state is refused. The next second is too long to wait, since a
    /// movement lasts hardly more than two.
    /// </summary>
    [Test]
    public async Task ARefusedAsk_IsAskedOnceMoreStraightAway()
    {
        var refused = false;
        await using var rig = new ListeningRig(now =>
        {
            if (now is not 1) return Reply.No;
            if (refused) return Reply.Yes;
            refused = true;
            return Reply.Refused;
        });

        rig.Pass(2);

        Notice[] one = [new Notice.Movement(ListeningRig.At(1), NoticingSensors.MotionSensor)];
        Assert.That(rig.Told, Is.EqualTo(one));
    }

    /// <summary>While the Eye keeps refusing, it is asked each second as always, and not twice.</summary>
    [Test]
    public async Task AnEyeThatKeepsRefusing_IsAskedEachSecond()
    {
        await using var rig = new ListeningRig(now => now is 0 ? Reply.No : Reply.Refused);

        rig.Pass(4);

        Assert.That(rig.Asked, Is.EqualTo(new double[] { 0, 1, 1, 2, 3, 4 }));
    }
}
