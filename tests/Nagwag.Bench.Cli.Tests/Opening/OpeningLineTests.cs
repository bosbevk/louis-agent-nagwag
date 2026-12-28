using Nagwag.Bench.Cli.Opening;
using Nagwag.Bench.Cli.Starting.Parts;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.State;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Bench.Cli.Tests.Opening;

/// <summary>What a person is told of an Eye, by what the read of its health brought.</summary>
public sealed class OpeningLineTests
{
    /// <summary>What is said of a watching Eye with no pretend part, after anything that isn't ok.</summary>
    private const string NonePretend = "This Eye says none of its parts is pretend.\nIt is in watching.";

    /// <summary>What the line of the pretend parts begins with.</summary>
    private const string Pretend = "Pretend, so nothing real happens there:";

    /// <summary>What is said of an Eye that takes a photo while it watches too.</summary>
    private const string TakesPhotos = "Its photo switch is on, so you can ask for a photo while it watches.";

    /// <summary>What is said of an Eye whose head isn't fitted.</summary>
    private const string CantTurn = "This Eye has no motors, so it can't turn.";

    /// <summary>What an Eye without motors says of its head.</summary>
    private static readonly PartHealth NoHead =
        new(DevicePart.HeadPosition, PartCondition.NotFitted, PartReason.NotFitted);

    /// <summary>
    /// One part in each condition a part can be in, and the lines it gains before and after what is pretend.
    /// </summary>
    private static readonly TestCaseData[] Conditions =
    [
        new(PartHealth.Ok(DevicePart.HeadPosition), "", ""),
        new(new PartHealth(DevicePart.HeadPosition, PartCondition.Degraded, PartReason.BadReadings),
            "Something is wrong with: head.\n", ""),
        new(new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, PartReason.HardwareFault),
            "Something is wrong with: head.\n", ""),
        new(NoHead, "", $"\n{CantTurn}"),
        new(new PartHealth(DevicePart.ThermalSensor, PartCondition.NotFitted, PartReason.NotFitted), "", ""),
        new(new PartHealth(DevicePart.HeadPosition, PartCondition.NotMonitored, PartReason.NoDriver), "", "")
    ];

    /// <summary>Some parts are pretend, so they are named, with what that means and the state the Eye is in.</summary>
    [Test]
    public void PretendParts_AreNamed_WithTheState()
    {
        var opening = Describe(pretend: [DevicePart.HeadPosition, DevicePart.Speaker]);

        Assert.That(opening, Is.EqualTo($"{Pretend} head, speaker.\nThe Eye is in watching."));
    }

    /// <summary>
    /// However much is wrong or pretend, it takes two lines: the real parts that are wrong, each once, and the pretend
    /// ones, which are never called wrong.
    /// </summary>
    [Test]
    public void WhatIsWrongOrPretend_TakesTwoLines()
    {
        PartHealth[] parts =
        [
            new(DevicePart.InfraredLights, PartCondition.Unavailable, PartReason.ProtectionLockout),
            new(DevicePart.Radar, PartCondition.Unavailable, PartReason.NoResponse),
            new(DevicePart.CameraModule, PartCondition.Degraded, PartReason.Overheated)
        ];
        MonitoringFault[] faults =
        [
            new(MonitoringKind.HealthCheck, [DevicePart.CameraModule, DevicePart.BoardLink, DevicePart.HeadPosition])
        ];
        var health = new HealthReply(OperatingState.Watching, Readiness.Ready, parts, null, faults,
            [DevicePart.HeadPosition, DevicePart.InfraredLights], SwitchState.Off, NewestEvent: null, PiWarmth.Unread);

        var opening = OpeningLine.Of(HealthRead.Of(health), EyeParts.Everything);

        Assert.That(opening, Is.EqualTo(
            "Something is wrong with: radar, camera, link to the siren's board.\n" +
            $"{Pretend} head, infrared lights.\nThe Eye is in watching."));
    }

    /// <summary>Every part a device can have is named in words, never by the name it travels by.</summary>
    [Test]
    public void EveryPart_IsNamedInPlainWords([Values] DevicePart part)
    {
        var broken = new PartHealth(part, PartCondition.Unavailable, PartReason.HardwareFault);

        var line = Describe([broken]).Split('\n')[0];

        Assert.That(line, Does.StartWith("Something is wrong with: ").And.Not.Contain("_").And.Not.EndWith(": ."));
    }

    /// <summary>Only an empty list says that no part is pretend.</summary>
    [Test]
    public void AnEmptyList_SaysNoneIsPretend() => Assert.That(Describe(), Is.EqualTo(NonePretend));

    /// <summary>The photo switch is told only when it is on: in every other case it opens nothing.</summary>
    [Test]
    public void ThePhotoSwitch_IsTold_OnlyWhenItIsOn([Values] SwitchState pictures)
    {
        var gained = pictures == SwitchState.On ? $"\n{TakesPhotos}" : "";

        Assert.That(Describe(pictures: pictures), Is.EqualTo($"{NonePretend}{gained}"));
    }

    /// <summary>A part that is worse than it should be is named with its reason, and no other is.</summary>
    [TestCaseSource(nameof(Conditions))]
    public void APart_IsNamedAsNotOk_OnlyWhenItIsDegradedOrUnavailable(PartHealth part, string before,
        string after) =>
        Assert.That(Describe([part]), Is.EqualTo($"{before}{NonePretend}{after}"));

    /// <summary>
    /// A radar or a motion sensor that broke before the chat opened is told by the name a person knows it by, since
    /// the chat can't notice anything with it.
    /// </summary>
    [TestCase(DevicePart.Radar, "radar")]
    [TestCase(DevicePart.HeatSensor, "motion sensor")]
    public void ASensorBrokenBeforeTheChat_IsTold(DevicePart sensor, string name)
    {
        var broken = new PartHealth(sensor, PartCondition.Unavailable, PartReason.NoResponse);

        Assert.That(Describe([broken]), Is.EqualTo($"Something is wrong with: {name}.\n{NonePretend}"));
    }

    /// <summary>The cases above hold every condition a part can be in, so a new one has to get its words.</summary>
    [Test]
    public void EveryCondition_HasItsCase() =>
        Assert.That(Conditions.Select(row => ((PartHealth)row.Arguments[0]!).Condition).Distinct(),
            Is.EquivalentTo(Enum.GetValues<PartCondition>()));

    /// <summary>
    /// That an Eye can't turn is said once, after its state and never as something that isn't ok, whatever parts of it
    /// are pretend. A pretend part says nothing of motors.
    /// </summary>
    [Test]
    public void ItSaysThisEyeHasNoMotors_Once()
    {
        var radar = new PartHealth(DevicePart.Radar, PartCondition.Degraded, PartReason.BadReadings);
        const string notOk = "Something is wrong with: radar.";
        const string pretend = $"{Pretend} speaker.\nThe Eye is in watching.";

        Assert.Multiple(() =>
        {
            Assert.That(Describe([NoHead, radar], pictures: SwitchState.On),
                Is.EqualTo($"{notOk}\n{NonePretend}\n{CantTurn}\n{TakesPhotos}"));
            Assert.That(Describe([NoHead], [DevicePart.Speaker]), Is.EqualTo($"{pretend}\n{CantTurn}"));
            Assert.That(Describe([PartHealth.Ok(DevicePart.HeadPosition)], [DevicePart.Speaker]),
                Is.EqualTo(pretend), "a head that isn't pretend is still a head");
        });
    }

    /// <summary>
    /// What the settings say isn't there is said once, after the troubles, and never as broken or unseen. A part that
    /// is there and fails is still named.
    /// </summary>
    [Test]
    public void NotHereYet_IsSaidOnce_AndNeverAsBroken()
    {
        PartHealth[] parts =
        [
            new(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.NoResponse),
            new(DevicePart.Radar, PartCondition.Unavailable, PartReason.NoResponse),
            new(DevicePart.HeatSensor, PartCondition.Degraded, PartReason.BadReadings),
            new(DevicePart.ThermalSensor, PartCondition.Unavailable, PartReason.NoResponse),
            new(DevicePart.Speaker, PartCondition.Degraded, PartReason.BadReadings)
        ];
        MonitoringFault[] faults =
        [
            new(MonitoringKind.PresenceSampling, [DevicePart.Radar, DevicePart.HeatSensor, DevicePart.CameraModule])
        ];
        var health = new HealthReply(OperatingState.Watching, Readiness.Ready, parts, null, faults, [],
            SwitchState.Off, NewestEvent: null, PiWarmth.Unread);

        var opening = OpeningLine.Of(HealthRead.Of(health), new EyeParts(Enum.GetValues<EyePart>()));

        Assert.That(opening, Is.EqualTo(
            $"Something is wrong with: camera.\n{NonePretend}\n" +
            "Not here yet: motion sensor, radar, heat camera, speaker."));
    }

    /// <summary>Before its first check a part isn't known to work, so it is named too, beside the others.</summary>
    [Test]
    public void APartNotCheckedYet_IsNamed()
    {
        PartHealth[] parts =
        [
            new(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.NotCheckedYet),
            new(DevicePart.Radar, PartCondition.Degraded, PartReason.BadReadings)
        ];

        Assert.That(Describe(parts), Is.EqualTo($"Something is wrong with: camera, radar.\n{NonePretend}"));
    }

    /// <summary>
    /// A part the Eye can't see now is named on the same line as what isn't ok, even when its last known health was
    /// fine, and it comes before the rest. The work the Eye holds isn't told.
    /// </summary>
    [Test]
    public void WhatTheEyeCantSee_IsNamed_AfterWhatIsntOk()
    {
        PartHealth[] parts =
        [
            PartHealth.Ok(DevicePart.Radar),
            new(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.NoResponse)
        ];
        var held = new HeldWork(OperatingState.Watching, WorkFailure.CameraOperationFailed);
        MonitoringFault[] faults =
        [
            new(MonitoringKind.PresenceSampling, [DevicePart.Radar, DevicePart.HeatSensor]),
            new(MonitoringKind.HealthCheck, [DevicePart.CameraModule])
        ];
        var reply = new HealthReply(OperatingState.Watching, Readiness.Ready, parts, held, faults, [],
            SwitchState.Off, NewestEvent: null, PiWarmth.Unread);

        Assert.That(OpeningLine.Of(HealthRead.Of(reply), EyeParts.Everything), Is.EqualTo(
            $"Something is wrong with: camera, radar, motion sensor.\n{NonePretend}"));
    }

    /// <summary>
    /// When the health couldn't be read that is said too, by the kind of failure alone, since its message may hold what
    /// the Eye wrote. What the settings say isn't there is said all the same.
    /// </summary>
    [Test]
    public void AReadThatFailed_IsSaidToBeUnread()
    {
        var failed = HealthRead.Unread(new HttpRequestException("\e[2JAll of it is real."));

        const string unread = "I couldn't read which parts of this Eye are pretend (HttpRequestException).\n" +
                              "Don't count its answers as the bench's.";
        Assert.Multiple(() =>
        {
            Assert.That(OpeningLine.Of(failed, EyeParts.Everything), Is.EqualTo(unread));
            Assert.That(OpeningLine.Of(failed, new EyeParts([EyePart.Speaker])),
                Is.EqualTo($"{unread}\nNot here yet: speaker."));
        });
    }

    /// <summary>
    /// What the person is told of a watching Eye with these parts, these of them pretend, and its photo switch so.
    /// </summary>
    private static string Describe(IReadOnlyList<PartHealth>? parts = null, IReadOnlyList<DevicePart>? pretend = null,
        SwitchState pictures = SwitchState.Off)
    {
        var health = new HealthReply(OperatingState.Watching, Readiness.Ready, parts ?? [], null, [], pretend ?? [],
            pictures, NewestEvent: null, PiWarmth.Unread);
        return OpeningLine.Of(HealthRead.Of(health), EyeParts.Everything);
    }
}
