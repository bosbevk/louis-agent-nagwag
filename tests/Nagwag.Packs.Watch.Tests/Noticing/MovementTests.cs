using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Noticing.State;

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

    /// <summary>
    /// Nothing is known before the first answer, so a yes there is a movement, and it says that it was there from the
    /// start. After a no it is a movement like any other.
    /// </summary>
    [TestCase(0, true)]
    [TestCase(1, false)]
    public async Task AYesAtTheStart_IsAMovementThatSaysSo(int yesAt, bool isFromTheStart)
    {
        await using var rig = new ListeningRig(now => now >= yesAt ? Reply.Yes : Reply.No);

        rig.Pass(3);

        Notice one = new Notice.Movement(ListeningRig.At(yesAt), NoticingSensors.MotionSensor)
        {
            IsFromTheStart = isFromTheStart
        };
        Assert.That(rig.Told, Is.EqualTo(new[] { one }));
    }

    /// <summary>
    /// When the other sensor joins the movement of the start, it says whether that was its own first reading too.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task ASensorThatJoinsTheStart_SaysWhetherItWasThereToo(bool isItsFirst)
    {
        await using var rig = new ListeningRig(now => now >= 1
            ? Reply.BothYes
            : Reply.Read(motionSensor: true, radar: isItsFirst ? null : false));

        rig.Pass(3);

        Notice[] two =
        [
            new Notice.Movement(ListeningRig.At(0), NoticingSensors.MotionSensor) { IsFromTheStart = true },
            new Notice.Joined(ListeningRig.At(0), NoticingSensors.Radar) { IsFromTheStart = isItsFirst }
        ];
        Assert.That(rig.Told, Is.EqualTo(two));
    }

    /// <summary>An ask with no reading is neither yes nor no, so the yes before it and the one after are one.</summary>
    [Test]
    public async Task NoReadingBetweenTwoYeses_IsOneMovement()
    {
        await using var rig = new ListeningRig(now => now is 2 ? Reply.Nothing : Reply.Yes);

        rig.Pass(4);

        Notice[] one =
        [
            new Notice.Movement(ListeningRig.At(0), NoticingSensors.MotionSensor) { IsFromTheStart = true }
        ];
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

        var later = new Notice.Movement(ListeningRig.At(comes), NoticingSensors.MotionSensor);
        Assert.That(rig.Told, Does.Contain(later with { At = ListeningRig.At(0), IsFromTheStart = true }));
        Assert.That(rig.Told.Contains(later), Is.EqualTo(isNew));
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

    /// <summary>The motion sensor's yes holds for five seconds, and only then is there nothing.</summary>
    [Test]
    public async Task TheMotionSensorsYes_HoldsForFiveSeconds()
    {
        await using var rig = new ListeningRig(now => now is 1 ? Reply.Yes : Reply.No);

        rig.Pass(8);

        Assert.That(Changes(rig), Is.EqualTo(new[]
        {
            (0d, SensorsNow.Nothing), (1d, SensorsNow.Notices), (6d, SensorsNow.Nothing)
        }));
    }

    /// <summary>The radar says no in the middle of a walk, so its yes holds for ten.</summary>
    [Test]
    public async Task TheRadarsYes_HoldsForTenSeconds()
    {
        await using var rig = new ListeningRig(now => now is 1 ? Reply.RadarYes : Reply.No);

        rig.Pass(13);

        Assert.That(Changes(rig), Is.EqualTo(new[]
        {
            (0d, SensorsNow.Nothing), (1d, SensorsNow.Notices), (11d, SensorsNow.Nothing)
        }));
    }

    /// <summary>A sensor that can't be heard never counts as nothing: the other one decides.</summary>
    [Test]
    public async Task ASilentSensor_LeavesTheOtherToDecide()
    {
        await using var rig = new ListeningRig(_ => Reply.Read(motionSensor: null, radar: true));

        rig.Pass(20);

        Assert.That(rig.Nows.Select(one => one.Now).Distinct(), Is.EqualTo(new[] { SensorsNow.Notices }));
    }

    /// <summary>One sensor that notices nothing while the other can't be heard is no quiet.</summary>
    [Test]
    public async Task WithOneSensorSilentAndTheOtherQuiet_ItIsNoQuiet()
    {
        await using var rig = new ListeningRig(_ => Reply.Read(motionSensor: null, radar: false));

        rig.Pass(20);

        Assert.That(rig.Nows.Last().Now, Is.EqualTo(SensorsNow.PartlyOut));
    }

    /// <summary>With neither heard, nobody knows, and that is never told as nothing.</summary>
    [Test]
    public async Task WithBothSensorsSilent_ItIsOut()
    {
        await using var rig = new ListeningRig(now => now < 3 ? Reply.No : Reply.Unread);

        rig.Pass(20);

        Assert.That(rig.Nows.Last().Now, Is.EqualTo(SensorsNow.Out));
    }

    /// <summary>An Eye that stops answering leaves nobody who knows.</summary>
    [Test]
    public async Task WithTheEyeSilent_ItIsOut()
    {
        await using var rig = new ListeningRig(now => now < 3 ? Reply.BothYes : Reply.Held);

        rig.Pass(30);

        Assert.That(rig.Nows.Last().Now, Is.EqualTo(SensorsNow.Out));
    }

    /// <summary>What the sensors were said to say, each time it became something else.</summary>
    private static IReadOnlyList<(double, SensorsNow)> Changes(ListeningRig rig) =>
        [.. rig.Nows.Where((one, index) => index == 0 || rig.Nows[index - 1].Now != one.Now)];
}
