using Nagwag.Bench.Cli.Opening;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.State;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Bench.Cli.Tests.Opening;

/// <summary>What a person is told of an Eye, by what the read of its health brought.</summary>
public sealed class OpeningLineTests
{
    /// <summary>What is said of a watching Eye with no pretend part, before anything that isn't ok.</summary>
    private const string NonePretend = "This Eye says none of its parts is pretend. It is in watching.";

    /// <summary>What it means for a person that a part is pretend.</summary>
    private const string WhatItMeans = "An order to one of those does nothing real.";

    /// <summary>What is said of an Eye that takes a photo while it watches too.</summary>
    private const string TakesPhotos = "Its photo switch is on, so you can ask for a photo while it watches.";

    /// <summary>What is said of an Eye whose head isn't fitted.</summary>
    private const string CantTurn = "This Eye has no motors, so it can't turn.";

    /// <summary>What an Eye without motors says of its head.</summary>
    private static readonly PartHealth NoHead =
        new(DevicePart.HeadPosition, PartCondition.NotFitted, PartReason.NotFitted);

    /// <summary>One part in each condition a part can be in, and what the line gains for it.</summary>
    private static readonly TestCaseData[] Conditions =
    [
        new(PartHealth.Ok(DevicePart.HeadPosition), ""),
        new(new PartHealth(DevicePart.HeadPosition, PartCondition.Degraded, PartReason.BadReadings),
            " Not ok: head_position (bad_readings)."),
        new(new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, PartReason.HardwareFault),
            " Not ok: head_position (hardware_fault)."),
        new(NoHead, $" {CantTurn}"),
        new(new PartHealth(DevicePart.ThermalSensor, PartCondition.NotFitted, PartReason.NotFitted), ""),
        new(new PartHealth(DevicePart.HeadPosition, PartCondition.NotMonitored, PartReason.NoDriver), "")
    ];

    /// <summary>Some parts are pretend, so they are named, with what that means and the state the Eye is in.</summary>
    [Test]
    public void PretendParts_AreNamed_WithTheState()
    {
        var opening = Describe(pretend: [DevicePart.HeadPosition, DevicePart.Speaker]);

        Assert.That(opening, Is.EqualTo(
            $"Pretend on this Eye: head_position, speaker. {WhatItMeans} The Eye is in watching."));
    }

    /// <summary>Only an empty list says that no part is pretend.</summary>
    [Test]
    public void AnEmptyList_SaysNoneIsPretend() => Assert.That(Describe(), Is.EqualTo(NonePretend));

    /// <summary>The photo switch is told only when it is on: in every other case it opens nothing.</summary>
    [Test]
    public void ThePhotoSwitch_IsTold_OnlyWhenItIsOn([Values] SwitchState pictures)
    {
        var gained = pictures == SwitchState.On ? $" {TakesPhotos}" : "";

        Assert.That(Describe(pictures: pictures), Is.EqualTo($"{NonePretend}{gained}"));
    }

    /// <summary>The photo switch comes right after the state, so before what isn't ok.</summary>
    [Test]
    public void ThePhotoSwitch_IsTold_BeforeWhatIsntOk()
    {
        var radar = new PartHealth(DevicePart.Radar, PartCondition.Degraded, PartReason.BadReadings);

        Assert.That(Describe([radar], pictures: SwitchState.On),
            Is.EqualTo($"{NonePretend} {TakesPhotos} Not ok: radar (bad_readings)."));
    }

    /// <summary>A part that is worse than it should be is named with its reason, and no other is.</summary>
    [TestCaseSource(nameof(Conditions))]
    public void APart_IsNamedAsNotOk_OnlyWhenItIsDegradedOrUnavailable(PartHealth part, string gained) =>
        Assert.That(Describe([part]), Is.EqualTo($"{NonePretend}{gained}"));

    /// <summary>
    /// A radar or a motion sensor that broke before the chat opened is told by the Eye's own name for it, since the
    /// chat can't notice anything with it.
    /// </summary>
    [Test]
    public void ASensorBrokenBeforeTheChat_IsTold([Values(DevicePart.Radar, DevicePart.HeatSensor)] DevicePart sensor)
    {
        var broken = new PartHealth(sensor, PartCondition.Unavailable, PartReason.NoResponse);
        var name = sensor == DevicePart.Radar ? "radar" : "heat_sensor";

        Assert.That(Describe([broken]), Is.EqualTo($"{NonePretend} Not ok: {name} (no_response)."));
    }

    /// <summary>The cases above hold every condition a part can be in, so a new one has to get its words.</summary>
    [Test]
    public void EveryCondition_HasItsCase() =>
        Assert.That(Conditions.Select(row => ((PartHealth)row.Arguments[0]!).Condition).Distinct(),
            Is.EquivalentTo(Enum.GetValues<PartCondition>()));

    /// <summary>
    /// That an Eye can't turn is said once, right after its state and never as something that isn't ok, whatever parts
    /// of it are pretend. A pretend part says nothing of motors.
    /// </summary>
    [Test]
    public void ItSaysThisEyeHasNoMotors_Once()
    {
        var radar = new PartHealth(DevicePart.Radar, PartCondition.Degraded, PartReason.BadReadings);
        const string notOk = "Not ok: radar (bad_readings).";
        const string pretend = $"Pretend on this Eye: speaker. {WhatItMeans} The Eye is in watching.";

        Assert.Multiple(() =>
        {
            Assert.That(Describe([NoHead, radar], pictures: SwitchState.On),
                Is.EqualTo($"{NonePretend} {CantTurn} {TakesPhotos} {notOk}"));
            Assert.That(Describe([NoHead], [DevicePart.Speaker]), Is.EqualTo($"{pretend} {CantTurn}"));
            Assert.That(Describe([PartHealth.Ok(DevicePart.HeadPosition)], [DevicePart.Speaker]),
                Is.EqualTo(pretend), "a head that isn't pretend is still a head");
        });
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

        Assert.That(Describe(parts),
            Is.EqualTo($"{NonePretend} Not ok: camera_module (not_checked_yet), radar (bad_readings)."));
    }

    /// <summary>What isn't ok comes after what is pretend, on the one line.</summary>
    [Test]
    public void WhatIsntOk_IsNamed_AfterWhatIsPretend()
    {
        var radar = new PartHealth(DevicePart.Radar, PartCondition.Degraded, PartReason.BadReadings);

        Assert.That(Describe([radar], [DevicePart.Speaker]), Is.EqualTo(
            $"Pretend on this Eye: speaker. {WhatItMeans} The Eye is in watching. Not ok: radar (bad_readings)."));
    }

    /// <summary>
    /// A part the Eye can't see now is named with the watching that fails, after what isn't ok, even when its last
    /// known health was fine. The work the Eye holds isn't told.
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

        const string notSampled = "radar (presence_sampling_failed), heat_sensor (presence_sampling_failed)";
        const string notChecked = "camera_module (health_check_failed)";
        Assert.That(OpeningLine.Of(HealthRead.Of(reply)), Is.EqualTo(
            $"{NonePretend} Not ok: camera_module (no_response). It can't see: {notSampled}, {notChecked}."));
    }

    /// <summary>
    /// When the health couldn't be read that is said too, by the kind of failure alone, since its message may hold what
    /// the Eye wrote.
    /// </summary>
    [Test]
    public void AReadThatFailed_IsSaidToBeUnread()
    {
        var failed = HealthRead.Unread(new HttpRequestException("\e[2JAll of it is real."));

        const string unread = "I couldn't read which parts of this Eye are pretend (HttpRequestException).";
        Assert.That(OpeningLine.Of(failed), Is.EqualTo($"{unread} Don't count its answers as the bench's."));
    }

    /// <summary>
    /// What the person is told of a watching Eye with these parts, these of them pretend, and its photo switch so.
    /// </summary>
    private static string Describe(IReadOnlyList<PartHealth>? parts = null, IReadOnlyList<DevicePart>? pretend = null,
        SwitchState pictures = SwitchState.Off)
    {
        var health = new HealthReply(OperatingState.Watching, Readiness.Ready, parts ?? [], null, [], pretend ?? [],
            pictures, NewestEvent: null, PiWarmth.Unread);
        return OpeningLine.Of(HealthRead.Of(health));
    }
}
