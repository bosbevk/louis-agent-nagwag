using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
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

namespace Nagwag.Devices.Service.Tests.Hosting.Stopping.SideBySide;

/// <summary>
/// The device's own stop, put together by hand around a test's lights and drivers on a clock that moves only when the
/// test moves it, once its start has qualified the lights or walked away from them.
/// </summary>
internal sealed class StopRig : IDisposable
{
    /// <summary>How long the start gives a driver, and the stop everything together.</summary>
    public static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);

    /// <summary>How long a test waits, in real time, for what should already have happened.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    /// <summary>A short real wait, in which what must not happen yet would have happened.</summary>
    public static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(200);

    /// <summary>The smallest step the clock can take.</summary>
    public static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    private readonly FrameStore _frames;

    /// <summary>A rig with a fresh clock, log and store.</summary>
    public StopRig() => _frames = new FrameStore(FrameLimits.Default, Clock);

    /// <summary>The clock the start and the stop run on.</summary>
    public FakeTimeProvider Clock { get; } = new();

    /// <summary>What the stop logged.</summary>
    public RecordingLogger<OrderlyStop> Log { get; } = new();

    /// <summary>Each part's health, once the stop is put together.</summary>
    public HealthRegister Register { get; private set; } = null!;

    /// <summary>
    /// The stop of a device with these lights and these drivers, once its start has qualified the lights and the sensor
    /// that must prove itself, or, walking away, once the start has walked away from them at its deadline.
    /// </summary>
    public async Task<OrderlyStop> StopAfterQualifyingAsync(
        HeldLights lights, IReadOnlyList<StoppingDriver> drivers, bool walkAway = false, HeldSensor? proving = null)
    {
        HealthRegister.Source[] sources =
        [
            new(new PretendCamera(), [DevicePart.CameraModule, DevicePart.HeadPosition]),
            new(_frames, [DevicePart.FrameStore]),
            new(new PretendPresenceSensor(), IPresenceSensor.Parts),
            new(new PretendSpeaker(), [DevicePart.Speaker]),
            new(lights, [DevicePart.InfraredLights])
        ];
        Register = new HealthRegister(DeviceProfile.Camera, sources, NullLogger<HealthRegister>.Instance);
        var overdue = new OverdueCalls(Clock, NullLogger<OverdueCalls>.Instance);
        var calls = new PartCalls(Register, overdue, camera: null);

        List<QualifyingDriver> qualifying = [new(lights, [DevicePart.InfraredLights])];
        List<Task> began = [lights.QualificationBegan];
        if (proving is not null)
        {
            qualifying.Add(new QualifyingDriver(proving, IPresenceSensor.Parts));
            began.Add(proving.QualificationBegan);
        }

        // Each attempt begins on a thread of its own, so the clock moves only once every driver was asked to qualify.
        var inhibit = new LightsInhibit(lights, calls, Clock);
        var qualification = new StartupQualification(qualifying, calls, Register, inhibit,
            Options.Create(new QualificationOptions { Deadline = Deadline }), Clock,
            NullLogger<StartupQualification>.Instance);
        var start = qualification.RunAsync(CancellationToken.None);
        if (walkAway)
        {
            await Task.WhenAll(began).WaitAsync(Patience).ConfigureAwait(false);
            Clock.Advance(Deadline);
        }

        await start.WaitAsync(Patience).ConfigureAwait(false);

        var options = Options.Create(new OrderlyStopOptions { Deadline = Deadline });
        return new OrderlyStop(inhibit, lights, drivers, qualification, calls, Register, options, Clock, Log);
    }

    /// <summary>
    /// Begins the stop on a thread of its own, so a call that blocks whoever asked never blocks the test.
    /// </summary>
    public static Task<IReadOnlyList<Exception>> Begin(OrderlyStop stop) => Task.Run(stop.RunAsync);

    /// <summary>Whether this came to its end within the patience, without moving the clock.</summary>
    public static async Task<bool> EndsAsync(Task task) =>
        await Task.WhenAny(task, Task.Delay(Patience)).ConfigureAwait(false) == task;

    /// <summary>
    /// Whether these parts' stops ended within the patience, once the device has had a moment to take note of it, so
    /// the clock may then be moved to the deadline.
    /// </summary>
    public static async Task<bool> EndedAndNotedAsync(params Task[] stops)
    {
        var ended = await EndsAsync(Task.WhenAll(stops)).ConfigureAwait(false);

        // The part's stop returns a few steps before the device has it as ended, and nothing tells when it has. A clock
        // moved in between would cut off a stop that had ended.
        await Task.Delay(Moment).ConfigureAwait(false);
        return ended;
    }

    /// <summary>The frame store's timer goes with the rig.</summary>
    public void Dispose() => _frames.Dispose();
}
