using Nagwag.Packs.Watch.Noticing;
using static Nagwag.Packs.Watch.Noticing.NoticingSensors;
using static Nagwag.Packs.Watch.Tests.Noticing.ListeningRig;

namespace Nagwag.Packs.Watch.Tests.Noticing.Answering;

/// <summary>When the Eye goes quiet, when only its sensors do, and what comes back first.</summary>
public sealed class EyeSilenceTests
{
    /// <summary>One loss names the last answer of the Eye as well as the last reading.</summary>
    [Test]
    public Task ALostEye_IsNotTwoDeadSensors() =>
        ExpectAsync(Both, now => now == 0 ? Reply.No : Reply.Nothing,
            (5, new Notice.CantHear(At(0), Both) { EyeSilentSince = At(0) }));

    /// <summary>The Eye can keep answering without a reading of either sensor.</summary>
    [Test]
    public Task TwoDeadSensors_AreNotALostEye() =>
        ExpectAsync(Both, now => now == 0 ? Reply.No : Reply.Unread,
            (5, new Notice.CantHear(At(0), Both)));

    /// <summary>The Eye has its own five seconds after the last answer without a reading.</summary>
    [Test]
    public Task AnEyeThatGoesAwayLater_IsToldThen() =>
        ExpectAsync(Both, now => now switch
        {
            0 => Reply.No,
            <= 3 => Reply.Unread,
            _ => Reply.Nothing
        }, (5, new Notice.CantHear(At(0), Both)),
            (8, new Notice.CantHear(At(0), Both) { EyeSilentSince = At(3) }));

    /// <summary>The loss of the Eye names both sensors even after the radar has fallen silent.</summary>
    [Test]
    public Task AnEyeThatGoesAway_WithOneSensorSilent() =>
        ExpectAsync(Both, now => now switch
        {
            0 => Reply.No,
            <= 6 => Reply.Read(motionSensor: false, radar: null),
            _ => Reply.Nothing
        }, (5, new Notice.CantHear(At(0), Radar)),
            (11, new Notice.CantHear(At(6), Both) { EyeSilentSince = At(6) }));

    /// <summary>The radar gets five more seconds when only the motion sensor comes back.</summary>
    [Test]
    public Task AnEyeBackWithOneSensor_StillNamesTheOther() =>
        ExpectAsync(Both, BackWith(Reply.Read(motionSensor: false, radar: null)),
            (5, new Notice.CantHear(At(0), Both) { EyeSilentSince = At(0) }),
            (10, new Notice.AnswersAgain(At(10), Both)),
            (10, new Notice.Gap(At(0), At(10), MotionSensor)),
            (10, new Notice.HeardAgain(At(10), MotionSensor)),
            (15, new Notice.CantHear(At(0), Radar)));

    /// <summary>Even an unreadable answer ends the Eye's silence.</summary>
    [Test]
    public Task AnEyeBackWithNoSensor_IsHeard_AndThenBothAreMissed() =>
        ExpectAsync(Both, BackWith(Reply.Unread),
            (5, new Notice.CantHear(At(0), Both) { EyeSilentSince = At(0) }),
            (10, new Notice.AnswersAgain(At(10), Both)),
            (15, new Notice.CantHear(At(0), Both)));

    /// <summary>The Eye can refuse for the rest of the minute without a word about the sensors.</summary>
    [Test]
    public Task AnEyeBackWithARefusal_IsHeard() =>
        ExpectAsync(Both, BackWith(Reply.Refused),
            (5, new Notice.CantHear(At(0), Both) { EyeSilentSince = At(0) }),
            (10, new Notice.AnswersAgain(At(10), Both)));

    /// <summary>Only the motion sensor is watched, even if the Eye sends a radar reading too.</summary>
    [Test]
    public async Task AnEyeWithOneSensor_TellsTheTwoApart()
    {
        await ExpectAsync(MotionSensor, now => now == 0 ? Reply.No : Reply.Read(motionSensor: null, radar: false),
            (5, new Notice.CantHear(At(0), MotionSensor)));
        await ExpectAsync(MotionSensor, BackWith(Reply.No),
            (5, new Notice.CantHear(At(0), MotionSensor) { EyeSilentSince = At(0) }),
            (10, new Notice.AnswersAgain(At(10), MotionSensor)),
            (10, new Notice.Gap(At(0), At(10), MotionSensor)),
            (10, new Notice.HeardAgain(At(10), MotionSensor)));
    }

    /// <summary>With no sensors to listen to, even a missing Eye gives no notice.</summary>
    [Test]
    public Task NothingListenedTo_TellsNothing() => ExpectAsync(None, _ => Reply.Nothing);

    /// <summary>The Eye answers at the start, falls silent and comes back at ten seconds.</summary>
    private static Func<double, Reply> BackWith(Reply answer) => now => now switch
    {
        0 => Reply.No,
        < 10 => Reply.Nothing,
        _ => answer
    };

    /// <summary>Checks every notice in order and the instant it was told through the first minute.</summary>
    private static async Task ExpectAsync(NoticingSensors listened, Func<double, Reply> script,
        params (int Second, Notice Notice)[] expected)
    {
        await using var rig = new ListeningRig(script, listened);
        var told = new List<(DateTimeOffset, Notice)>();
        rig.OnTold = notice => told.Add((rig.Clock.GetUtcNow(), notice));
        rig.Pass(60);

        Assert.That(rig.Ended, Is.Empty);
        Assert.That(rig.Told, Is.EqualTo(expected.Select(row => row.Notice)));
        Assert.That(told, Is.EqualTo(expected.Select(row => (At(row.Second), row.Notice))));
    }
}
