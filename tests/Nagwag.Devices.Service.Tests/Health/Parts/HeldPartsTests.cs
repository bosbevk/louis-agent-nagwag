using Microsoft.Extensions.Logging;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Tests.Health.Fakes;

namespace Nagwag.Devices.Service.Tests.Health.Parts;

/// <summary>
/// A part whose driver never proved itself is held unavailable, for the reason it was given, until the program stops:
/// nothing a driver says later lifts or replaces it, the register stops asking that driver, and a camera whose lights
/// are held is still ready. And the register logs a line when a part's answered health changes.
/// </summary>
public sealed class HeldPartsTests
{
    private static readonly PartHealth Held =
        new(DevicePart.InfraredLights, PartCondition.Unavailable, PartReason.DriverTimedOut);

    private FrameStore _frames = null!;
    private PretendSpeaker _speaker = null!;
    private HeldHealthDriver _lights = null!;
    private RecordingLogger<HealthRegister> _log = null!;
    private HealthRegister _register = null!;

    /// <summary>A camera's register, its lights answered by a driver that waits for the test.</summary>
    [SetUp]
    public void SetUp()
    {
        _frames = new FrameStore(FrameLimits.Default, TimeProvider.System);
        _speaker = new PretendSpeaker();
        _lights = new HeldHealthDriver();
        _log = new RecordingLogger<HealthRegister>();
        HealthRegister.Source[] sources =
        [
            new(new PretendCamera(), [DevicePart.CameraModule, DevicePart.HeadPosition]),
            new(_frames, [DevicePart.FrameStore]),
            new(new PretendPresenceSensor(), [DevicePart.Radar, DevicePart.HeatSensor]),
            new(_speaker, [DevicePart.Speaker]),
            new(_lights, [DevicePart.InfraredLights])
        ];
        _register = new HealthRegister(DeviceProfile.Camera, sources, _log);
    }

    /// <summary>The frame store's timer goes with it.</summary>
    [TearDown]
    public void TearDown() => _frames.Dispose();

    /// <summary>
    /// A held part reads driver_timed_out in the health reply and in a failed need, and, the lights being optional,
    /// leaves the camera ready without its driver ever being asked.
    /// </summary>
    [Test]
    public async Task AHeldPart_ReadsItsReason_AndTheCameraIsStillReady()
    {
        var held = _register.Hold([DevicePart.InfraredLights], PartReason.DriverTimedOut);

        var report = await _register.RefreshAsync(CancellationToken.None);
        var need = _register.Check(new CapabilityRule([DevicePart.InfraredLights]));

        Assert.Multiple(() =>
        {
            Assert.That(held, Is.True);
            Assert.That(HealthOf(DevicePart.InfraredLights), Is.EqualTo(Held));
            Assert.That(_register.Report(OperatingState.Watching, [], SwitchState.Off, newestEvent: null,
                PiWarmth.Unread).Parts, Has.Member(Held));
            Assert.That(need.Failing, Is.EqualTo(new[] { Held }));
            Assert.That(report.Readiness, Is.EqualTo(Readiness.Ready));
            Assert.That(_lights.Asked, Is.Zero);
        });
    }

    /// <summary>A check that began before the hold and ends ok afterwards marks nothing healthy.</summary>
    [Test]
    public async Task ALateSuccess_MarksNothingHealthy()
    {
        var refreshing = _register.RefreshAsync(CancellationToken.None);
        await WaitUntilAskedAsync();

        _register.Hold([DevicePart.InfraredLights], PartReason.DriverTimedOut);
        _lights.Answer(0, PartHealth.Ok(DevicePart.InfraredLights));
        await refreshing;

        Assert.That(HealthOf(DevicePart.InfraredLights), Is.EqualTo(Held));
    }

    /// <summary>Neither a later fault nor a second hold for another reason replaces the first reason.</summary>
    [Test]
    public void ALaterFault_DoesntReplaceTheHold()
    {
        _register.Hold([DevicePart.InfraredLights], PartReason.DriverTimedOut);

        var markedDown = _register.MarkDown(DevicePart.InfraredLights, PartReason.HardwareFault);
        var heldAgain = _register.Hold([DevicePart.InfraredLights], PartReason.NoResponse);

        Assert.Multiple(() =>
        {
            Assert.That(markedDown, Is.False);
            Assert.That(heldAgain, Is.False);
            Assert.That(HealthOf(DevicePart.InfraredLights), Is.EqualTo(Held));
        });
    }

    /// <summary>
    /// A part whose answered health changes its condition or reason logs one line, at a warning when it isn't ok; the
    /// same answer again logs none.
    /// </summary>
    [Test]
    public async Task AnAnsweredChange_LogsOneLine()
    {
        _register.Hold([DevicePart.InfraredLights], PartReason.DriverTimedOut);
        await _register.RefreshAsync(CancellationToken.None);
        var degraded = new PartHealth(DevicePart.Speaker, PartCondition.Degraded, PartReason.Overheated);
        _speaker.Answer(degraded);
        var before = _log.Lines.Count;

        await _register.RefreshAsync(CancellationToken.None);
        var afterChange = _log.Lines.Skip(before).ToList();
        await _register.RefreshAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(afterChange, Has.Count.EqualTo(1));
            Assert.That(afterChange[0].Level, Is.EqualTo(LogLevel.Warning));
            Assert.That(afterChange[0].Text, Does.Contain("speaker").And.Contain("degraded").And.Contain("overheated"));
            Assert.That(_log.Lines, Has.Count.EqualTo(before + 1));
        });
    }

    /// <summary>Waits until the lights' driver has been asked for its first check.</summary>
    private async Task WaitUntilAskedAsync()
    {
        while (_lights.Asked == 0)
            await Task.Delay(1);
    }

    /// <summary>One part's health as the register holds it now.</summary>
    private PartHealth HealthOf(DevicePart part) => _register.Parts.Single(health => health.Part == part);
}
