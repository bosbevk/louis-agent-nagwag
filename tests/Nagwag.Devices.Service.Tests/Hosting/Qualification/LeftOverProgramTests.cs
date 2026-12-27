using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Running;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Control.Presence;
using Nagwag.Testing.Clocks;

namespace Nagwag.Devices.Service.Tests.Hosting.Qualification;

/// <summary>
/// A whole start with the shipped numbers while a camera program still runs that an earlier run left behind: the camera
/// waits up to five seconds for it to go, never starts another beside it, and is down only when it stays.
/// </summary>
public sealed class LeftOverProgramTests
{
    /// <summary>How long the camera waits between two looks.</summary>
    private static readonly TimeSpan LookPeriod = TimeSpan.FromMilliseconds(250);

    /// <summary>How long a test waits, in real time, for the start.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>The program the earlier run left behind.</summary>
    private static readonly RunningProgram LeftOver = new(4711, "left-over-still");

    private readonly ConcurrentQueue<TimedStill> _started = [];
    private readonly ConcurrentQueue<CameraNote> _notes = [];
    private DeadlineClock _clock = null!;
    private FailingPresence _presence = null!;
    private TimeSpan _leftOverFor;
    private int _looks;

    /// <summary>A fresh clock at the start, with nothing started or noted yet.</summary>
    [SetUp]
    public void SetUp()
    {
        _clock = new DeadlineClock(new DateTimeOffset(2026, 12, 24, 21, 0, 0, TimeSpan.Zero));
        _presence = new FailingPresence();
        _started.Clear();
        _notes.Clear();
        _looks = 0;
    }

    /// <summary>
    /// A program that goes within the five seconds holds the camera's own back until it has gone, and then the camera
    /// works, with nobody starting anything again.
    /// </summary>
    [TestCase(3.0, 12)]
    [TestCase(4.9, 20)]
    public async Task AProgramThatGoesInTime_IsWaitedFor_AndTheCameraWorks(double seconds, int looksUntilGone)
    {
        _leftOverFor = TimeSpan.FromSeconds(seconds);
        var starting = StartAsync();

        await MoveOverLooksAsync(looksUntilGone - 1);
        Assert.That(_started, Is.Empty, "a second program was started beside the one left over");
        await MoveOverLooksAsync(1);
        await FinishTheStillAsync(starting);
        await using var device = await starting;

        Assert.That(ModuleOf(device), Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
    }

    /// <summary>
    /// A program that is still there after five seconds keeps the camera down, named in what the camera notes, with
    /// nothing started beside it, while the service runs and its sensors are read.
    /// </summary>
    [Test]
    public async Task AProgramThatStays_KeepsOnlyTheCameraDown()
    {
        _leftOverFor = TimeSpan.MaxValue;
        var starting = StartAsync();
        await MoveOverLooksAsync(20);
        await ControllerRig.UntilAsync(() => !_started.IsEmpty || starting.IsCompleted, "The end of the start");
        Assert.That(_started, Is.Empty, "a second program was started beside the one left over");
        await using var device = await starting;

        var failure = _notes.Single(note => note.Finding == CameraFinding.StillFailed).Failure;
        Assert.Multiple(() =>
        {
            Assert.That(failure?.Cause, Is.EqualTo(CameraCause.HeldElsewhere));
            Assert.That(failure?.Detail, Is.EqualTo("4711 left-over-still"));
            Assert.That(ModuleOf(device),
                Is.EqualTo(new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.InUse)));
        });

        var states = device.Services.GetRequiredService<CameraStates>();
        await ControllerRig.UntilAsync(() => states.Current == OperatingState.Fault, "The device's Fault");
        int reads = _presence.Reads.Reached;
        _clock.Advance(TimeSpan.FromSeconds(1));
        await ControllerRig.UntilAsync(() => _presence.Reads.Reached > reads, "The sensors' next reading");
    }

    /// <summary>
    /// A start that waits four seconds and then takes a still for almost the whole time one may have ends with a
    /// working camera: neither the still's own time nor the start's counts the wait against it.
    /// </summary>
    [Test]
    public async Task ASlowStillAfterTheWait_StillCounts()
    {
        _leftOverFor = TimeSpan.FromSeconds(4);
        var starting = StartAsync();
        await MoveOverLooksAsync(16);
        await ControllerRig.UntilAsync(() => !_started.IsEmpty, "The camera's own program");

        _clock.Advance(TimeSpan.FromSeconds(6.9));
        await FinishTheStillAsync(starting);
        await using var device = await starting;

        Assert.That(ModuleOf(device), Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
    }

    /// <summary>The whole service with the real camera's driver, the rest pretend, on the test's clock.</summary>
    private Task<InMemoryDeviceHost> StartAsync()
    {
        var began = _clock.GetUtcNow();
        var hardware = new RpicamCameraHardware(new StillSettings(), RpicamLimits.Provisional, _clock,
            _ => StartAStill(), () => FindWhatIsLeft(began));
        return InMemoryDeviceHost.StartAsync(DeviceProfile.FixedCamera, builder => builder
            .WithCamera(inputs => new CameraDriver(inputs.Hardware,
                inputs.BuildWatch(new CameraHeat(HeatLimits.Highest, inputs.Time)), new QueuedJournal(_notes),
                inputs.Time))
            .WithCameraHardware(() => hardware)
            .WithPresenceSensor(_presence)
            .WithThermalSensor(new PretendThermalSensor())
            .WithSpeaker(new PretendSpeaker())
            .WithEventFlow(new PretendEventFlow())
            .WithWebHost(web => web.ConfigureServices(services => services.AddSingleton<TimeProvider>(_clock))));
    }

    /// <summary>What a look finds: the program left over, until its time since the start has passed.</summary>
    private RunningProgram? FindWhatIsLeft(DateTimeOffset began)
    {
        var found = _clock.GetUtcNow() - began < _leftOverFor ? LeftOver : null;
        Interlocked.Increment(ref _looks);
        return found;
    }

    /// <summary>The camera's own program, kept for the test to play.</summary>
    private TimedStill StartAStill()
    {
        var still = new TimedStill();
        _started.Enqueue(still);
        return still;
    }

    /// <summary>
    /// Moves the clock on over this many looks, one at a time, each once the camera waits after the one before.
    /// </summary>
    private async Task MoveOverLooksAsync(int count)
    {
        for (int moved = 0; moved < count; moved++)
        {
            int looks = Math.Max(1, Volatile.Read(ref _looks));
            await ControllerRig.UntilAsync(() => _clock.CountSet(LookPeriod) == looks, $"The wait after look {looks}");
            _clock.Advance(LookPeriod);
            await ControllerRig.UntilAsync(() => Volatile.Read(ref _looks) == looks + 1, $"Look {looks + 1}");
        }
    }

    /// <summary>
    /// Has the camera's own program give its picture, unless the start has ended without one, and waits for the start.
    /// </summary>
    private async Task FinishTheStillAsync(Task starting)
    {
        await ControllerRig.UntilAsync(() => !_started.IsEmpty || starting.IsCompleted, "The camera's own program");
        if (_started.TryPeek(out var still)) await still.FinishAsync();
        await starting.WaitAsync(Patience);
    }

    /// <summary>What the device says of its camera's module.</summary>
    private static PartHealth ModuleOf(InMemoryDeviceHost device) =>
        device.Services.GetRequiredService<HealthRegister>().Parts
            .Single(health => health.Part == DevicePart.CameraModule);

    /// <summary>Keeps what the camera's driver notes.</summary>
    private sealed class QueuedJournal(ConcurrentQueue<CameraNote> notes) : ICameraJournal
    {
        /// <inheritdoc />
        public void Write(CameraNote note) => notes.Enqueue(note);
    }
}
