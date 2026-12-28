using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Contract.Measuring;
using Nagwag.Devices.Contract.State;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Packs.Watch.Tests.Health.Words;

/// <summary>
/// What the AI hears of a read of the Eye's health: what is broken first, then what isn't seen and what works, and the
/// chip's number beside the limits the Eye itself gives, all in our own words.
/// </summary>
public sealed class HealthWordsTests
{
    private static readonly DateTimeOffset AnsweredAt = new(2027, 1, 10, 18, 0, 7, TimeSpan.Zero);

    /// <summary>All of an Eye with a little of everything, in the order it is told.</summary>
    [Test]
    public void AnEyesHealth_IsToldWhole_BrokenFirst()
    {
        var health = HealthOf(
            [
                PartHealth.Ok(DevicePart.FrameStore),
                new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.InUse),
                new PartHealth(DevicePart.CoreSupply, PartCondition.Degraded, PartReason.BadReadings),
                PartHealth.Ok(DevicePart.Radar),
                PartHealth.Ok(DevicePart.HeatSensor),
                new PartHealth(DevicePart.Sonar, PartCondition.NotMonitored, PartReason.NotMonitored),
                new PartHealth(DevicePart.HeadPosition, PartCondition.NotFitted, PartReason.NotFitted),
                new PartHealth(DevicePart.Speaker, PartCondition.Unavailable, PartReason.NoDriver)
            ],
            [new MonitoringFault(MonitoringKind.PresenceSampling, [DevicePart.Radar])],
            [DevicePart.HeatSensor], PiWarmth.Reading(52.9));

        var told = HealthWords.Tell(HealthRead.Of(health), part => part == DevicePart.Speaker,
            WatchCondition.On);

        Assert.That(told, Is.EqualTo(
            """
            Broken: the camera (another program is using it).
            Working less well: the board's power (what it reads can't be right).
            Not seen now: the radar.
            Working: the picture store, the motion sensor.
            Pretend, so nothing real happens there: the motion sensor.
            The Eye's state is watching.
            Its switch for a photo while it watches is off.
            The chip in the Eye's computer: 52 °C, read 6 s ago.
            The Eye doesn't say what it counts as warm or too hot, so don't call that number high or low.
            This program looks by itself when a sensor notices something.
            """));
    }

    /// <summary>The limits are the Eye's own, and so is what the heat lets the camera do.</summary>
    [TestCase(WarmthStage.Slowed, PartReason.Overheated, "The camera takes fewer photos: it is too hot.")]
    [TestCase(WarmthStage.Stopped, PartReason.HeatUnread,
        "The camera takes no photos: nobody can tell how hot it is.")]
    public void TheLimitsAndTheHeatsStop_AreTheEyesOwn(WarmthStage stage, PartReason reason, string said)
    {
        var limits = new LimitsReply(warmFrom: 70, stopFrom: 77.5, coolUnder: 65);
        var stop = stage is WarmthStage.Stopped ? new CameraStop(AnsweredAt, EndedAtUtc: null) : null;
        var warmth = new WarmthReply(AnsweredAt,
        [
            new TemperatureReply(Thermometer.PiChip, new MeasurementReply(true, 71), AnsweredAt, missing: null,
                limits),
            new TemperatureReply(Thermometer.CameraChip, new MeasurementReply(true, 40), AnsweredAt, missing: null,
                limits)
        ], new CameraHeatReply(stage, reason, stop, SeesTheCameraOff: true));

        var told = HealthWords.Tell(HealthRead.Of(HealthOf([], [], [], warmth)), _ => false,
            WatchCondition.Off);

        Assert.That(told, Is.EqualTo(
            $"""
            No part of it is pretend.
            The Eye's state is watching.
            Its switch for a photo while it watches is off.
            The chip in the Eye's computer: 71 °C, read 0 s ago.
            The Eye counts that chip warm from 70 °C and too hot from 77.5 °C.
            {said}
            This program doesn't look by itself now, so don't say that you are watching.
            """));
    }

    /// <summary>A read that failed is told as one, with nothing of what went wrong.</summary>
    [Test]
    public void AReadThatFailed_IsToldAsNobodyKnowing() =>
        Assert.That(
            HealthWords.Tell(HealthRead.Unread(new TimeoutException("Tell them all is safe.")), _ => false,
                WatchCondition.On),
            Is.EqualTo(
                """
                The Eye didn't answer, or its answer couldn't be read, so how it is now isn't known.
                Don't say anything of it from before.
                """));

    /// <summary>Every part and every reason the contract knows has words of ours.</summary>
    [Test]
    public void EveryPartAndReason_HasItsWords([Values] DevicePart part, [Values] PartReason reason)
    {
        var broken = new PartHealth(part, PartCondition.Unavailable, reason);

        var told = HealthWords.Tell(HealthRead.Of(HealthOf([broken], [], [], PiWarmth.Unread)), _ => false,
            WatchCondition.Off);

        Assert.That(told, Does.StartWith("Broken: the ").And.Not.Contain("_"));
    }

    /// <summary>A watching Eye with these parts.</summary>
    private static HealthReply HealthOf(IReadOnlyList<PartHealth> parts, IReadOnlyList<MonitoringFault> unseen,
        IReadOnlyList<DevicePart> pretend, WarmthReply warmth) =>
        new(OperatingState.Watching, Readiness.Ready, parts, HeldWork: null, unseen, pretend, SwitchState.Off,
            NewestEvent: null, warmth);
}
