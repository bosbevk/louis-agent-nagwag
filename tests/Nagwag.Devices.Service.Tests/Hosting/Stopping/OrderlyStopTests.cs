using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.TimedOut;
using Nagwag.Devices.Service.Hosting.Qualification;
using Nagwag.Devices.Service.Hosting.Stopping;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.Tests.Health.Fakes;
using Nagwag.Devices.Service.Tests.Hosting.Qualification;

namespace Nagwag.Devices.Service.Tests.Hosting.Stopping;

/// <summary>
/// The device's own stop, after the host's: the lights' inhibit first, then the stop of lights that qualified in this
/// start, and the abandoned attempts, all within one deadline on the device's clock and no longer.
/// </summary>
public sealed class OrderlyStopTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);

    private FakeTimeProvider _time = null!;
    private FrameStore _frames = null!;
    private RecordingLogger<OrderlyStop> _log = null!;

    /// <summary>A fresh clock and log for each test.</summary>
    [SetUp]
    public void SetUp()
    {
        _time = new FakeTimeProvider();
        _frames = new FrameStore(FrameLimits.Default, _time);
        _log = new RecordingLogger<OrderlyStop>();
    }

    /// <summary>The frame store's timer goes with it.</summary>
    [TearDown]
    public void TearDown() => _frames.Dispose();

    /// <summary>Lights that qualified are inhibited first, then stopped.</summary>
    [Test]
    public async Task QualifiedLights_AreInhibitedFirst_ThenStopped()
    {
        var lights = new HeldLights(held: false);
        var stop = await StopAfterQualifyingAsync(lights);

        var failures = await stop.RunAsync().WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Multiple(() =>
        {
            Assert.That(lights.Asked, Is.EqualTo(new[] { "qualify", "qualified", "inhibit", "stop" }));
            Assert.That(failures, Is.Empty);
        });
    }

    /// <summary>An inhibit that fails is logged and handed back, and the lights' stop is still asked.</summary>
    [Test]
    public async Task AFailedInhibit_IsHandedBack_AndTheLightsStillStop()
    {
        var lights = new HeldLights(held: false) { InhibitFails = true };
        var stop = await StopAfterQualifyingAsync(lights);

        var failures = await stop.RunAsync().WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Multiple(() =>
        {
            Assert.That(lights.Asked, Is.EqualTo(new[] { "qualify", "qualified", "inhibit", "stop" }));
            Assert.That(failures, Has.Count.EqualTo(1));
            Assert.That(_log.Lines, Has.Count.EqualTo(1));
        });
    }

    /// <summary>
    /// Lights that never qualified in this start are inhibited, and their stop is never asked; their abandoned
    /// attempt, never completing, is logged and handed back as a failure of the stop.
    /// </summary>
    [Test]
    public async Task LightsThatNeverQualified_AreOnlyInhibited()
    {
        var lights = new HeldLights();
        var stop = await StopAfterQualifyingAsync(lights, walkAway: true);

        var stopping = stop.RunAsync();
        _time.Advance(Deadline);
        var failures = await stopping.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Multiple(() =>
        {
            Assert.That(lights.Asked, Is.EqualTo(new[] { "qualify", "inhibit" }));
            Assert.That(_log.Lines, Has.Count.EqualTo(1));
            Assert.That(failures, Has.Count.EqualTo(1));
        });
    }

    /// <summary>A stop of the lights that hangs is walked away from at the deadline, logged and handed back.</summary>
    [Test]
    public async Task AHungStop_IsWalkedAwayFrom_AtTheDeadline()
    {
        var lights = new HeldLights(held: false) { StopHangs = true };
        var stop = await StopAfterQualifyingAsync(lights);

        var stopping = stop.RunAsync();
        var waited = !stopping.IsCompleted;
        _time.Advance(Deadline);
        var failures = await stopping.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Multiple(() =>
        {
            Assert.That(waited, Is.True);
            Assert.That(_log.Lines, Has.Count.EqualTo(1));
            Assert.That(failures, Has.Count.EqualTo(1));
        });
    }

    /// <summary>
    /// The stop of a camera with these lights, once its start has qualified them, or, walking away, once the start
    /// has walked away from them at its deadline.
    /// </summary>
    private async Task<OrderlyStop> StopAfterQualifyingAsync(HeldLights lights, bool walkAway = false)
    {
        HealthRegister.Source[] sources =
        [
            new(new PretendCamera(), [DevicePart.CameraModule, DevicePart.HeadPosition]),
            new(_frames, [DevicePart.FrameStore]),
            new(new PretendPresenceSensor(), [DevicePart.Radar, DevicePart.HeatSensor]),
            new(new PretendSpeaker(), [DevicePart.Speaker]),
            new(lights, [DevicePart.InfraredLights])
        ];
        var register = new HealthRegister(DeviceProfile.Camera, sources, NullLogger<HealthRegister>.Instance);
        var overdue = new OverdueCalls(_time, NullLogger<OverdueCalls>.Instance);
        var calls = new PartCalls(register, overdue, camera: null);
        var qualification = new StartupQualification([new QualifyingDriver(lights, [DevicePart.InfraredLights])],
            calls, register, Options.Create(new QualificationOptions { Deadline = Deadline }), _time,
            NullLogger<StartupQualification>.Instance);
        // The attempt begins on a thread of its own, so the clock moves only once the lights were asked to qualify.
        var qualifying = qualification.RunAsync(CancellationToken.None);
        if (walkAway)
        {
            await lights.QualificationBegan.WaitAsync(TimeSpan.FromSeconds(5));
            _time.Advance(Deadline);
        }

        await qualifying.WaitAsync(TimeSpan.FromSeconds(5));

        var options = Options.Create(new OrderlyStopOptions { Deadline = Deadline });
        return new OrderlyStop(new LightsInhibit(lights, calls), lights, [], qualification, calls, register, options,
            _time, _log);
    }
}
