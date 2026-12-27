using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Tests.Health.Fakes;
using Nagwag.Devices.Service.Tests.Health.Reporting;

namespace Nagwag.Devices.Service.Tests.Health;

/// <summary>
/// The register starts each part given unchecked, each other not fitted and each part with no driver not monitored,
/// keeps what the drivers answer, marks a part down at once, and says whether everything the camera needs works.
/// </summary>
public class HealthRegisterTests
{
    private PretendCamera _camera = null!;
    private PretendPresenceSensor _presence = null!;
    private PretendSpeaker _speaker = null!;
    private FrameStore _frames = null!;

    /// <summary>A camera's pretend parts, all ok, and a frame store of its own.</summary>
    [SetUp]
    public void SetUp()
    {
        _camera = new PretendCamera();
        _presence = new PretendPresenceSensor();
        _speaker = new PretendSpeaker();
        _frames = new FrameStore(FrameLimits.Default, TimeProvider.System);
    }

    /// <summary>The frame store's timer goes with it.</summary>
    [TearDown]
    public void TearDown() => _frames.Dispose();

    /// <summary>
    /// Before any check, a part given is unavailable and not checked yet, the thermal sensor not given is not fitted,
    /// and a part with no driver is not monitored. Nothing has failed, so the register waits.
    /// </summary>
    [Test]
    public void ANewRegister_HoldsEachPartAsItWasGiven_AndWaits()
    {
        var register = RegisterWithoutTheThermalSensor();

        Assert.Multiple(() =>
        {
            Assert.That(HealthOf(register, DevicePart.Speaker),
                Is.EqualTo(new PartHealth(DevicePart.Speaker, PartCondition.Unavailable, PartReason.NotCheckedYet)));
            Assert.That(HealthOf(register, DevicePart.ThermalSensor),
                Is.EqualTo(new PartHealth(DevicePart.ThermalSensor, PartCondition.NotFitted, PartReason.NotFitted)));
            Assert.That(HealthOf(register, DevicePart.Microphones),
                Is.EqualTo(new PartHealth(DevicePart.Microphones, PartCondition.NotMonitored, PartReason.NoDriver)));
            Assert.That(register.Readiness, Is.EqualTo(Readiness.Waiting));
        });
    }

    /// <summary>The register always holds the whole hardware, in the inventory's order.</summary>
    [Test]
    public void TheRegister_HoldsEveryPart_InOrder() =>
        Assert.That(RegisterWithoutTheThermalSensor().Parts.Select(health => health.Part),
            Is.EqualTo(Enum.GetValues<DevicePart>()));

    /// <summary>
    /// Once every driver answered ok, every part given is ok and the camera is ready, while a part with no driver
    /// stays not monitored and the thermal sensor not fitted.
    /// </summary>
    [Test]
    public async Task EveryDriverOk_MakesTheCameraReady_AndClaimsNothingElse()
    {
        var register = RegisterWithoutTheThermalSensor();

        await register.RefreshAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(register.Readiness, Is.EqualTo(Readiness.Ready));
            Assert.That(HealthOf(register, DevicePart.FrameStore), Is.EqualTo(PartHealth.Ok(DevicePart.FrameStore)));
            Assert.That(HealthOf(register, DevicePart.Sonar).Condition, Is.EqualTo(PartCondition.NotMonitored));
            Assert.That(HealthOf(register, DevicePart.ThermalSensor).Condition, Is.EqualTo(PartCondition.NotFitted));
        });
    }

    /// <summary>The radar failed while the heat sensor holds: presence holds, so the camera is still ready.</summary>
    [Test]
    public async Task TheRadarFailed_WithTheHeatSensorOk_LeavesTheCameraReady()
    {
        var register = RegisterWithoutTheThermalSensor();
        var silent = new PartHealth(DevicePart.Radar, PartCondition.Unavailable, PartReason.NoResponse);
        _presence.Answer(silent);

        await register.RefreshAsync(CancellationToken.None);

        Assert.That(HealthOf(register, DevicePart.Radar), Is.EqualTo(silent));
        Assert.That(register.Readiness, Is.EqualTo(Readiness.Ready));
    }

    /// <summary>Both presence parts failed: presence is lost, and with it the camera.</summary>
    [Test]
    public async Task BothPresencePartsFailed_LosesTheCamera()
    {
        var register = RegisterWithoutTheThermalSensor();
        _presence.Answer(new PartHealth(DevicePart.Radar, PartCondition.Unavailable, PartReason.NoResponse));
        _presence.Answer(new PartHealth(DevicePart.HeatSensor, PartCondition.Degraded, PartReason.BadReadings));

        await register.RefreshAsync(CancellationToken.None);

        Assert.That(register.Readiness, Is.EqualTo(Readiness.Lost));
    }

    /// <summary>A required part answering degraded is lost too: a required part is ok or it is a fault.</summary>
    [Test]
    public async Task ARequiredPartDegraded_LosesTheCamera()
    {
        var register = RegisterWithoutTheThermalSensor();
        _speaker.Answer(new PartHealth(DevicePart.Speaker, PartCondition.Degraded, PartReason.Overheated));

        await register.RefreshAsync(CancellationToken.None);

        Assert.That(register.Readiness, Is.EqualTo(Readiness.Lost));
    }

    /// <summary>
    /// A required part marked down before any check loses the camera at once, though the others haven't answered.
    /// </summary>
    [Test]
    public void ARequiredPartMarkedDown_LosesTheCamera_BeforeAnyCheck()
    {
        var register = RegisterWithoutTheThermalSensor();

        register.MarkDown(DevicePart.CameraModule, PartReason.NoResponse);

        Assert.That(HealthOf(register, DevicePart.CameraModule),
            Is.EqualTo(new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.NoResponse)));
        Assert.That(register.Readiness, Is.EqualTo(Readiness.Lost));
    }

    /// <summary>
    /// A mark-down answers whether it changed the part: the first does, the same again doesn't, and another reason
    /// does, so whoever logs it logs each change once.
    /// </summary>
    [Test]
    public void AMarkDown_AnswersWhetherItChangedThePart()
    {
        var register = RegisterWithoutTheThermalSensor();

        var first = register.MarkDown(DevicePart.Radar, PartReason.NoResponse);
        var again = register.MarkDown(DevicePart.Radar, PartReason.NoResponse);
        var other = register.MarkDown(DevicePart.Radar, PartReason.BadReadings);

        Assert.That(new[] { first, again, other }, Is.EqualTo(new[] { true, false, true }));
    }

    /// <summary>
    /// With every part given and ok, one part marked down loses the camera exactly when it is one the camera can't
    /// work without: its module, its frame store, its head's position or its speaker. Any other leaves it ready.
    /// </summary>
    [Test]
    public async Task OnePartDown_LosesTheCamera_ExactlyWhenItIsRequired([Values] DevicePart part)
    {
        HealthRegister.Source thermal = new(new PretendThermalSensor(), [DevicePart.ThermalSensor]);
        var register =
            new HealthRegister(DeviceProfile.Camera, SourcesOf(_camera, thermal), NullLogger<HealthRegister>.Instance);
        await register.RefreshAsync(CancellationToken.None);

        register.MarkDown(part, PartReason.HardwareFault);

        var expected = RequiredByTheCamera.Contains(part) ? Readiness.Lost : Readiness.Ready;
        Assert.That(register.Readiness, Is.EqualTo(expected));
    }

    /// <summary>
    /// A part not fitted, or with no driver, can't be marked down, and the mark-down says it changed nothing: nothing
    /// answers for it.
    /// </summary>
    [TestCase(DevicePart.ThermalSensor, PartCondition.NotFitted)]
    [TestCase(DevicePart.Microphones, PartCondition.NotMonitored)]
    public void APartNobodyAnswersFor_IsNeverMarkedDown(DevicePart part, PartCondition stays)
    {
        var register = RegisterWithoutTheThermalSensor();

        var changed = register.MarkDown(part, PartReason.HardwareFault);

        Assert.Multiple(() =>
        {
            Assert.That(HealthOf(register, part).Condition, Is.EqualTo(stays));
            Assert.That(changed, Is.False);
        });
    }

    /// <summary>A driver answering for a part the device wasn't given changes nothing for that part.</summary>
    [Test]
    public async Task AnAnswerForAPartNotGiven_IsLeftOut()
    {
        // The camera's driver answers for the thermal sensor too, which the device wasn't given.
        var camera =
            new CountingHealthDriver(DevicePart.CameraModule, DevicePart.HeadPosition, DevicePart.ThermalSensor);
        var register = new HealthRegister(DeviceProfile.Camera, SourcesOf(camera), NullLogger<HealthRegister>.Instance);

        await register.RefreshAsync(CancellationToken.None);

        Assert.That(HealthOf(register, DevicePart.ThermalSensor).Condition, Is.EqualTo(PartCondition.NotFitted));
    }

    /// <summary>
    /// A refresh that makes the camera ready announces it once, with the first revision, and answers the same.
    /// </summary>
    [Test]
    public async Task ARefreshThatMakesTheCameraReady_AnnouncesItOnce_AndAnswersIt()
    {
        var register = RegisterWithoutTheThermalSensor();
        var heard = Listen(register);

        var answered = await register.RefreshAsync(CancellationToken.None);

        var ready = new HealthRegister.ReadinessReport(Readiness.Ready, 1);
        Assert.Multiple(() =>
        {
            Assert.That(heard, Is.EqualTo(new[] { ready }));
            Assert.That(answered, Is.EqualTo(ready));
        });
    }

    /// <summary>A required part marked down announces the camera lost at once, with the next revision.</summary>
    [Test]
    public async Task ARequiredPartMarkedDown_AnnouncesLost_WithTheNextRevision()
    {
        var register = RegisterWithoutTheThermalSensor();
        await register.RefreshAsync(CancellationToken.None);
        var heard = Listen(register);

        register.MarkDown(DevicePart.Speaker, PartReason.HardwareFault);

        Assert.That(heard, Is.EqualTo(new[] { new HealthRegister.ReadinessReport(Readiness.Lost, 2) }));
    }

    /// <summary>A refresh that finds the camera as it was announces nothing, and answers the revision it has.</summary>
    [Test]
    public async Task ARefreshThatChangesNothing_AnnouncesNothing()
    {
        var register = RegisterWithoutTheThermalSensor();
        await register.RefreshAsync(CancellationToken.None);
        var heard = Listen(register);

        var answered = await register.RefreshAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(heard, Is.Empty);
            Assert.That(answered, Is.EqualTo(new HealthRegister.ReadinessReport(Readiness.Ready, 1)));
        });
    }

    /// <summary>
    /// A lost radar while the heat sensor holds presence leaves the camera ready, so nothing is announced.
    /// </summary>
    [Test]
    public async Task ARadarLostWhileTheHeatSensorHolds_AnnouncesNothing()
    {
        var register = RegisterWithoutTheThermalSensor();
        await register.RefreshAsync(CancellationToken.None);
        var heard = Listen(register);

        register.MarkDown(DevicePart.Radar, PartReason.NoResponse);

        Assert.That(heard, Is.Empty);
    }

    /// <summary>
    /// A check begun before the camera module was marked down, answering ok only afterwards, can't undo the mark-down:
    /// the module stays down, and nothing more is announced.
    /// </summary>
    [Test]
    public async Task AnOkThatArrivesLate_CannotUndoAMarkDown()
    {
        var held = new HeldHealthDriver();
        var register = RegisterWithAHeldCamera(held);
        var heard = Listen(register);

        var refresh = register.RefreshAsync(CancellationToken.None);
        register.MarkDown(DevicePart.CameraModule, PartReason.NoResponse);
        held.Answer(0, CameraOk);
        await refresh;

        Assert.Multiple(() =>
        {
            Assert.That(HealthOf(register, DevicePart.CameraModule),
                Is.EqualTo(new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.NoResponse)));
            Assert.That(heard, Is.EqualTo(new[] { new HealthRegister.ReadinessReport(Readiness.Lost, 1) }));
        });
    }

    /// <summary>
    /// A check begun after the mark-down that answers ok brings the module back, and the camera with it.
    /// </summary>
    [Test]
    public async Task ACheckBegunAfterAMarkDown_BringsThePartBack()
    {
        var held = new HeldHealthDriver();
        var register = RegisterWithAHeldCamera(held);

        register.MarkDown(DevicePart.CameraModule, PartReason.NoResponse);
        var refresh = register.RefreshAsync(CancellationToken.None);
        held.Answer(0, CameraOk);
        await refresh;

        Assert.Multiple(() =>
        {
            Assert.That(HealthOf(register, DevicePart.CameraModule),
                Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
            Assert.That(register.Readiness, Is.EqualTo(Readiness.Ready));
        });
    }

    /// <summary>
    /// Of two checks under way at once, the later one's answer stands, even when the earlier answers last.
    /// </summary>
    [Test]
    public async Task OfTwoChecksAtOnce_TheLaterOnesAnswerStands_EvenWhenTheEarlierAnswersLast()
    {
        var held = new HeldHealthDriver();
        var register = RegisterWithAHeldCamera(held);
        var stopped = new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.NoResponse);

        var earlier = register.RefreshAsync(CancellationToken.None);
        var later = register.RefreshAsync(CancellationToken.None);
        held.Answer(1, stopped, PartHealth.Ok(DevicePart.HeadPosition));
        held.Answer(0, CameraOk);
        await Task.WhenAll(earlier, later);

        Assert.That(HealthOf(register, DevicePart.CameraModule), Is.EqualTo(stopped));
    }

    /// <summary>
    /// While a check waits on its driver, another thread still reads the register at once, and so does a listener's,
    /// told of a change: the register holds nothing while either waits.
    /// </summary>
    [Test]
    public async Task NothingIsHeld_WhileADriverIsAsked_OrAListenerIsTold()
    {
        var held = new HeldHealthDriver();
        var register = RegisterWithAHeldCamera(held);
        var readWhileTold = false;
        register.ReadinessChanged += _ => readWhileTold = Task.Run(() => register.Parts).Wait(Patience);

        var refresh = register.RefreshAsync(CancellationToken.None);
        // A read that the register held up would still be waiting when the patience runs out.
        var askedRead = Task.Run(() => register.Readiness);
        var readWhileAsked = await Task.WhenAny(askedRead, Task.Delay(Patience)) == askedRead;
        held.Answer(0, CameraOk);
        await refresh;

        Assert.Multiple(() =>
        {
            Assert.That(readWhileAsked, Is.True);
            Assert.That(readWhileTold, Is.True);
        });
    }

    /// <summary>A new register holds no work, since the controller's work has never failed.</summary>
    [Test]
    public void ANewRegister_HoldsNoWork() => Assert.That(RegisterWithoutTheThermalSensor().HeldWork, Is.Null);

    /// <summary>
    /// Held work is kept with its state and its error, apart from the parts: readiness and its revision stay as they
    /// were, nothing is announced, and no part is marked down.
    /// </summary>
    [Test]
    public async Task HeldWork_IsKeptApartFromTheParts_AndMovesNeitherReadinessNorItsRevision()
    {
        var register = RegisterWithoutTheThermalSensor();
        await register.RefreshAsync(CancellationToken.None);
        var partsBefore = register.Parts;
        var heard = Listen(register);

        register.MarkWorkHeld(OperatingState.Watching, WorkFailure.CameraOperationFailed);
        var answered = await register.RefreshAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(register.HeldWork,
                Is.EqualTo(new HeldWork(OperatingState.Watching, WorkFailure.CameraOperationFailed)));
            Assert.That(answered, Is.EqualTo(new HealthRegister.ReadinessReport(Readiness.Ready, 1)));
            Assert.That(heard, Is.Empty);
            Assert.That(register.Parts, Is.EqualTo(partsBefore));
        });
    }

    /// <summary>Cleared, the register holds no work again, and still announces nothing.</summary>
    [Test]
    public async Task HeldWorkCleared_IsGone()
    {
        var register = RegisterWithoutTheThermalSensor();
        await register.RefreshAsync(CancellationToken.None);
        register.MarkWorkHeld(OperatingState.Recovery, WorkFailure.ControllerWorkFailed);
        var heard = Listen(register);

        register.ClearHeldWork();

        Assert.Multiple(() =>
        {
            Assert.That(register.HeldWork, Is.Null);
            Assert.That(heard, Is.Empty);
        });
    }

    /// <summary>Presence holds while either the radar or the heat sensor is ok, and nothing is named failing.</summary>
    [TestCase(DevicePart.Radar)]
    [TestCase(DevicePart.HeatSensor)]
    public async Task ARule_IsMet_WhileAnyOfItsPartsIsOk(DevicePart down)
    {
        var register = RegisterWithoutTheThermalSensor();
        await register.RefreshAsync(CancellationToken.None);

        register.MarkDown(down, PartReason.NoResponse);
        var check = register.Check(Presence);

        Assert.Multiple(() =>
        {
            Assert.That(check.IsMet, Is.True);
            Assert.That(check.Failing, Is.Empty);
        });
    }

    /// <summary>With both presence parts down the rule fails, naming each part with its own reason, in order.</summary>
    [Test]
    public async Task ARule_IsNotMet_WhenEveryPartHasFailed_NamingEach()
    {
        var register = RegisterWithoutTheThermalSensor();
        await register.RefreshAsync(CancellationToken.None);

        register.MarkDown(DevicePart.Radar, PartReason.NoResponse);
        register.MarkDown(DevicePart.HeatSensor, PartReason.BadReadings);
        var check = register.Check(Presence);

        Assert.Multiple(() =>
        {
            Assert.That(check.IsMet, Is.False);
            Assert.That(check.Failing,
                Is.EqualTo(new[]
                {
                    new PartHealth(DevicePart.Radar, PartCondition.Unavailable, PartReason.NoResponse),
                    new PartHealth(DevicePart.HeatSensor, PartCondition.Unavailable, PartReason.BadReadings)
                }));
        });
    }

    /// <summary>A part that works, but only just, doesn't meet a need: only ok does.</summary>
    [Test]
    public async Task ADegradedPart_DoesNotMeetARule()
    {
        var degraded = new PartHealth(DevicePart.Speaker, PartCondition.Degraded, PartReason.Overheated);
        var register = RegisterWithoutTheThermalSensor();
        _speaker.Answer(degraded);
        await register.RefreshAsync(CancellationToken.None);

        var check = register.Check(new CapabilityRule([DevicePart.Speaker]));

        Assert.Multiple(() =>
        {
            Assert.That(check.IsMet, Is.False);
            Assert.That(check.Failing, Is.EqualTo(new[] { degraded }));
        });
    }

    /// <summary>
    /// A part not checked yet, not fitted or not monitored doesn't meet a need either, and is named as the register
    /// holds it.
    /// </summary>
    [TestCase(DevicePart.Speaker, PartCondition.Unavailable)]
    [TestCase(DevicePart.ThermalSensor, PartCondition.NotFitted)]
    [TestCase(DevicePart.Sonar, PartCondition.NotMonitored)]
    public void APartNotOk_DoesNotMeetARule(DevicePart part, PartCondition condition)
    {
        var register = RegisterWithoutTheThermalSensor();

        var check = register.Check(new CapabilityRule([part]));

        Assert.Multiple(() =>
        {
            Assert.That(check.IsMet, Is.False);
            Assert.That(check.Failing.Single().Condition, Is.EqualTo(condition));
        });
    }

    /// <summary>How long a read from another thread may take before the register counts as held.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    /// <summary>The camera's two parts, both ok, as its driver answers them.</summary>
    private static readonly PartHealth[] CameraOk =
        [PartHealth.Ok(DevicePart.CameraModule), PartHealth.Ok(DevicePart.HeadPosition)];

    /// <summary>Presence, which the radar or the heat sensor gives.</summary>
    private static readonly CapabilityRule Presence = new([DevicePart.Radar, DevicePart.HeatSensor]);

    /// <summary>The parts a camera can't work without, written out here rather than read from its profile.</summary>
    private static readonly HashSet<DevicePart> RequiredByTheCamera =
        [DevicePart.CameraModule, DevicePart.FrameStore, DevicePart.HeadPosition, DevicePart.Speaker];

    /// <summary>A register for the camera's profile, given every part but the thermal sensor.</summary>
    private HealthRegister RegisterWithoutTheThermalSensor() =>
        new(DeviceProfile.Camera, SourcesOf(_camera), NullLogger<HealthRegister>.Instance);

    /// <summary>The same register, its camera's two parts answered by a held driver, asked first.</summary>
    private HealthRegister RegisterWithAHeldCamera(HeldHealthDriver held) =>
        new(DeviceProfile.Camera, SourcesOf(held), NullLogger<HealthRegister>.Instance);

    /// <summary>
    /// Every part but the thermal sensor, each with its own driver, the camera's two parts this one's, asked first,
    /// then any more given.
    /// </summary>
    private HealthRegister.Source[] SourcesOf(IReportsHealth camera, params HealthRegister.Source[] more) =>
    [
        new(camera, [DevicePart.CameraModule, DevicePart.HeadPosition]),
        new(_frames, [DevicePart.FrameStore]),
        new(_presence, [DevicePart.Radar, DevicePart.HeatSensor]),
        new(_speaker, [DevicePart.Speaker]),
        .. more
    ];

    /// <summary>
    /// A way of watching that fails is reported with the parts it can't see, beside their last health, which stays as
    /// it was, and the device waits meanwhile; once it sees them again, it is gone.
    /// </summary>
    [Test]
    public async Task AWatchThatFails_IsReportedBesideThePartsLastHealth_UntilItSeesThemAgain()
    {
        var register = RegisterWithoutTheThermalSensor();
        await register.RefreshAsync(CancellationToken.None);

        register.MarkMonitoringFailed(MonitoringKind.PresenceSampling, [DevicePart.HeatSensor, DevicePart.Radar]);
        var failing = register.Report(OperatingState.Watching, [], SwitchState.Off, newestEvent: null, PiWarmth.Unread);
        register.ClearMonitoringFailed(MonitoringKind.PresenceSampling, [DevicePart.HeatSensor, DevicePart.Radar]);

        Assert.Multiple(() =>
        {
            Assert.That(failing.Monitoring.Select(InWords),
                Is.EqualTo((string[])["PresenceSampling: Radar, HeatSensor"]));
            Assert.That(HealthOf(register, DevicePart.Radar), Is.EqualTo(PartHealth.Ok(DevicePart.Radar)));
            Assert.That(failing.Readiness, Is.EqualTo(Readiness.Waiting));
            Assert.That(register.Report(OperatingState.Watching, [], SwitchState.Off, newestEvent: null,
                PiWarmth.Unread).Monitoring, Is.Empty);
        });
    }

    /// <summary>
    /// Each part a way of watching can't see stands on its own, so one driver's checks coming back leaves another's
    /// still failing, and every kind is reported in its own order with its parts in the inventory's.
    /// </summary>
    [Test]
    public void EachPartAWatchCantSee_StandsOnItsOwn()
    {
        var register = RegisterWithoutTheThermalSensor();

        register.MarkMonitoringFailed(MonitoringKind.HealthCheck, [DevicePart.Speaker]);
        register.MarkMonitoringFailed(MonitoringKind.HealthCheck, [DevicePart.HeadPosition, DevicePart.CameraModule]);
        register.MarkMonitoringFailed(MonitoringKind.PresenceSampling, [DevicePart.Radar]);
        register.ClearMonitoringFailed(MonitoringKind.HealthCheck, [DevicePart.Speaker]);

        var reported = register
            .Report(OperatingState.Watching, [], SwitchState.Off, newestEvent: null, PiWarmth.Unread);
        Assert.That(reported.Monitoring.Select(InWords),
            Is.EqualTo((string[])["PresenceSampling: Radar", "HealthCheck: CameraModule, HeadPosition"]));
    }

    /// <summary>A failing way of watching and its parts, as one line a test can compare.</summary>
    private static string InWords(MonitoringFault fault) => $"{fault.Monitor}: {string.Join(", ", fault.Parts)}";

    /// <summary>Every readiness the register announces from now on, in the order it announces them.</summary>
    private static List<HealthRegister.ReadinessReport> Listen(HealthRegister register)
    {
        List<HealthRegister.ReadinessReport> heard = [];
        register.ReadinessChanged += heard.Add;
        return heard;
    }

    /// <summary>One part's health as the register holds it now.</summary>
    private static PartHealth HealthOf(HealthRegister register, DevicePart part) =>
        register.Parts.Single(health => health.Part == part);
}
