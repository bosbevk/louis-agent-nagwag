using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Control.Events;
using Nagwag.Devices.Service.Control.Presence;
using Nagwag.Devices.Service.Control.Work;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Guards;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Presence;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Control.Presence;
using Nagwag.Devices.Service.Tests.Health.Fakes;
using Nagwag.Devices.Service.Tools;

namespace Nagwag.Devices.Service.Tests.Control;

/// <summary>
/// The camera's controller put together by hand over the pretend parts and a pretend event flow, on a clock that
/// moves only when a test moves it, with its settings at their defaults.
/// </summary>
internal sealed class ControllerRig : IAsyncDisposable
{
    /// <summary>The area the camera watches.</summary>
    public const string Area = "front-yard";

    /// <summary>How long a test waits, in real time, for the controller to reach a state.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>When a test's clock starts: nine at night.</summary>
    public static readonly DateTimeOffset NineAtNight = new(2026, 12, 7, 21, 0, 0, TimeSpan.Zero);

    /// <summary>How far the clock moves at a time when a test lets time pass: one sample period.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(500);

    private readonly FrameStore _frames;
    private readonly CameraController _controller;

    /// <summary>The controller and everything it reads, on the pretend camera, not yet started.</summary>
    public ControllerRig()
        : this(new PretendCamera())
    {
    }

    /// <summary>The controller and everything it reads, on this camera, not yet started.</summary>
    public ControllerRig(ICamera camera)
        : this(camera, new FakeTimeProvider(NineAtNight))
    {
    }

    /// <summary>The controller and everything it reads, on the pretend camera and this clock, not started.</summary>
    public ControllerRig(FakeTimeProvider clock)
        : this(new PretendCamera(), clock)
    {
    }

    /// <summary>The controller and everything it reads, on this camera and this clock, not yet started.</summary>
    private ControllerRig(ICamera camera, FakeTimeProvider clock)
    {
        Clock = clock;
        Camera = camera;
        States = new CameraStates(Clock);
        Work = new CameraWork(States);
        _frames = new FrameStore(FrameLimits.Default, Clock);
        // A camera with no thermal sensor, each driver answering for its own parts.
        HealthRegister.Source[] sources =
        [
            new(camera, [DevicePart.CameraModule, DevicePart.HeadPosition]),
            new(_frames, [DevicePart.FrameStore]),
            new(Presence, [DevicePart.Radar, DevicePart.HeatSensor]),
            new(new PretendSpeaker(), [DevicePart.Speaker])
        ];
        Register = new HealthRegister(DeviceProfile.Camera, sources, NullLogger<HealthRegister>.Instance);
        Ledger = new EventLedger(Area, new ClosedRequests(), NullLogger<EventLedger>.Instance);

        // The controller's own work turns the head through the camera's work, as a caller's job does.
        var options = Options.Create(new ControllerOptions());
        var calls = new PartCalls(Register);
        var range = Options.Create(new CameraOptions());
        var head = new HeadTurns(camera, Work, calls, range);
        var sweep = new Sweep(head, range, options, Clock);
        var ongoing = new OngoingWork(sweep, new RecoveryReturn(head, options, Clock), Queue, Clock, WorkLogger);

        var actions = new ControllerActions(Register, Queue, options, Clock);
        var evidence = new PresenceEvidence(Register);
        var sampler =
            new PresenceSampler(Presence, evidence, calls, Register, States, Queue, options, Clock, SamplerLogger);
        var reader = new FlowReader(Flow, Queue, Clock, FlowLogger);
        _controller = new CameraController(
            Signal, States, Ledger, Register, Queue, actions, ongoing, sampler, reader, Logger);
    }

    /// <summary>The clock, at nine at night when a test starts.</summary>
    public FakeTimeProvider Clock { get; }

    /// <summary>The camera the controller turns.</summary>
    public ICamera Camera { get; }

    /// <summary>What the camera is busy with, which a caller's job and the controller's turns share.</summary>
    public CameraWork Work { get; }

    /// <summary>The pretend radar and heat sensor, sensing nobody and failing never until a test says.</summary>
    public FailingPresence Presence { get; } = new();

    /// <summary>The pretend event flow, as the board would write it.</summary>
    public PretendEventFlow Flow { get; } = new();

    /// <summary>The signal the service opens once its addresses are checked.</summary>
    public StartupSignal Signal { get; } = new();

    /// <summary>The input every source writes into.</summary>
    public ControlQueue Queue { get; } = new();

    /// <summary>The camera's state now.</summary>
    public CameraStates States { get; }

    /// <summary>What the camera knows of its events.</summary>
    public EventLedger Ledger { get; }

    /// <summary>Each part's health.</summary>
    public HealthRegister Register { get; }

    /// <summary>What the controller logged.</summary>
    public RecordingLogger<CameraController> Logger { get; } = new();

    /// <summary>What the controller's ongoing work logged.</summary>
    public RecordingLogger<OngoingWork> WorkLogger { get; } = new();

    /// <summary>What the flow reader logged.</summary>
    public RecordingLogger<FlowReader> FlowLogger { get; } = new();

    /// <summary>What the presence sampler logged.</summary>
    public RecordingLogger<PresenceSampler> SamplerLogger { get; } = new();

    /// <summary>The controller's own run, once it has started.</summary>
    public Task? Running => _controller.ExecuteTask;

    /// <summary>Starts the controller, which waits for the start signal.</summary>
    public Task StartAsync() => _controller.StartAsync(CancellationToken.None);

    /// <summary>Starts the controller, opens the start signal, and waits for Boot's check to bring Watching.</summary>
    public async Task StartWatchingAsync()
    {
        await StartAsync();
        Signal.Open();
        await UntilAsync(OperatingState.Watching);
    }

    /// <summary>Waits, in real time, for the camera to reach this state, without moving the clock.</summary>
    public async Task UntilAsync(OperatingState state)
    {
        using var patience = new CancellationTokenSource(Patience);
        while (States.Current != state)
        {
            if (patience.IsCancellationRequested)
                Assert.Fail($"The camera stayed in {States.Current} and never reached {state}.");
            await Task.Delay(TimeSpan.FromMilliseconds(5), CancellationToken.None);
        }
    }

    /// <summary>
    /// Lets time pass a sample period at a time until the camera reaches this state, at most this long, and answers
    /// how much time passed.
    /// </summary>
    public async Task<TimeSpan> PassTimeUntilAsync(OperatingState state, TimeSpan most)
    {
        var from = Clock.GetUtcNow();
        while (States.Current != state)
        {
            if (Clock.GetUtcNow() - from > most)
                Assert.Fail($"The camera stayed in {States.Current} and never reached {state} in {most}.");
            Clock.Advance(Tick);
            await Task.Delay(TimeSpan.FromMilliseconds(5), CancellationToken.None);
        }

        return Clock.GetUtcNow() - from;
    }

    /// <summary>
    /// Lets time pass a sample period at a time until this holds, at most this long, and answers how much time
    /// passed.
    /// </summary>
    public async Task<TimeSpan> PassTimeUntilAsync(Func<bool> holds, string what, TimeSpan most)
    {
        var from = Clock.GetUtcNow();
        while (!holds())
        {
            if (Clock.GetUtcNow() - from > most)
                Assert.Fail($"{what} never came in {most}.");
            Clock.Advance(Tick);
            await Task.Delay(TimeSpan.FromMilliseconds(5), CancellationToken.None);
        }

        return Clock.GetUtcNow() - from;
    }

    /// <summary>Waits, in real time, until this holds, without moving the clock.</summary>
    public static async Task UntilAsync(Func<bool> holds, string what)
    {
        using var patience = new CancellationTokenSource(Patience);
        while (!holds())
        {
            if (patience.IsCancellationRequested)
                Assert.Fail($"{what} never came.");
            await Task.Delay(TimeSpan.FromMilliseconds(5), CancellationToken.None);
        }
    }

    /// <summary>The radar sees someone this far away.</summary>
    public static PresenceReading Radar(double metres) => new(new RadarReading(true, metres), new HeatReading(false));

    /// <summary>Neither sensor senses anyone.</summary>
    public static PresenceReading Nobody() => new(new RadarReading(false, 0), new HeatReading(false));

    /// <summary>Lets this much time pass, a sample period at a time.</summary>
    public async Task PassTimeAsync(TimeSpan time)
    {
        for (var passed = TimeSpan.Zero; passed < time; passed += Tick)
        {
            Clock.Advance(Tick);
            await Task.Delay(TimeSpan.FromMilliseconds(5), CancellationToken.None);
        }
    }

    /// <summary>The sensors read this from now on, and time passes until the camera reaches this state.</summary>
    public Task<TimeSpan> SenseUntilAsync(PresenceReading reading, OperatingState state)
    {
        Presence.Sense(reading);
        return PassTimeUntilAsync(state, TimeSpan.FromSeconds(60));
    }

    /// <summary>Someone is sensed, and the event that wakes the camera is its id.</summary>
    public async Task<DeviceEventId> WakeAsync(PresenceReading reading)
    {
        Presence.Sense(reading);
        // The state turns before the ledger opens the event, so time passes until the event is there.
        await PassTimeUntilAsync(() => Ledger.Driving is not null, "The wake's event", TimeSpan.FromSeconds(60));
        Assert.That(States.Current, Is.EqualTo(OperatingState.Detection));
        return Ledger.Driving!.Value;
    }

    /// <summary>Stops the controller and lets go of what it held.</summary>
    public async ValueTask DisposeAsync()
    {
        await _controller.StopAsync(CancellationToken.None);
        _controller.Dispose();
        States.Dispose();
        _frames.Dispose();
    }
}
