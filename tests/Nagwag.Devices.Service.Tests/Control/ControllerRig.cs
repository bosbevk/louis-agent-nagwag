using System.Diagnostics;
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
using Nagwag.Devices.Service.Control.Lights;
using Nagwag.Devices.Service.Control.Presence;
using Nagwag.Devices.Service.Control.Work;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Guards;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.Noticed;
using Nagwag.Devices.Service.Health.TimedOut;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.Presence;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.Settings.Retries;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Camera.Pace;
using Nagwag.Devices.Service.Tests.Clocks;
using Nagwag.Devices.Service.Tests.Control.Lights;
using Nagwag.Devices.Service.Tests.Control.Presence;
using Nagwag.Devices.Service.Tests.Health.Fakes;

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

    /// <summary>The controller and everything it reads, its presence read under these settings, not started.</summary>
    public ControllerRig(PresenceOptions presence)
        : this(new PretendCamera(), new FakeTimeProvider(NineAtNight), presence: presence)
    {
    }

    /// <summary>The controller and everything it reads, on this camera, trying again by these settings.</summary>
    public ControllerRig(ICamera camera, RetriesOptions retries)
        : this(camera, new FakeTimeProvider(NineAtNight), retries: retries)
    {
    }

    /// <summary>
    /// The controller and everything it reads, on this camera and this clock, with these lights or none, these
    /// presence settings or the defaults and these retries or the defaults, not yet started.
    /// </summary>
    private ControllerRig(ICamera camera, FakeTimeProvider clock, RigLights? lights = null,
        PresenceOptions? presence = null, RetriesOptions? retries = null)
    {
        Clock = clock;
        SamplerClock = new SamplerClock(clock);
        Camera = camera;
        Lights = lights;
        States = new CameraStates(Clock);
        Work = new CameraWork(States, Clock);
        _frames = new FrameStore(FrameLimits.Default, Clock);
        // A camera with no thermal sensor, each driver answering for its own parts.
        HealthRegister.Source[] sources =
        [
            new(camera, [DevicePart.CameraModule, DevicePart.HeadPosition]),
            new(_frames, [DevicePart.FrameStore]),
            new(Presence, [DevicePart.Radar, DevicePart.HeatSensor]),
            new(new PretendSpeaker(), [DevicePart.Speaker]),
            .. lights is null ? [] : new HealthRegister.Source[] { new(lights.Driver, [DevicePart.InfraredLights]) }
        ];
        Register = new HealthRegister(DeviceProfile.Camera, sources, NullLogger<HealthRegister>.Instance);
        Ledger = new EventLedger(
            Area, new ClosedRequests(), NewestEvent, OpenPace.Create(), States, LedgerLogger);

        // The controller's own work turns the head through the camera's work, as a caller's job does.
        var options = Options.Create(new ControllerOptions());
        Overdue = new OverdueCalls(Clock, OverdueLogger);
        var calls = new PartCalls(Register, Overdue, camera: null);
        var range = Options.Create(new CameraOptions());
        var head = new HeadTurns(camera, Work, calls, range);
        var sweep = new Sweep(head, options, Clock);
        var tries = Options.Create(retries ?? new RetriesOptions());
        Ongoing = new OngoingWork(sweep, new RecoveryReturn(head, options, Clock), Queue, Clock, tries, WorkLogger);

        // The lights, when fitted, are reached only through their one turn, and the scene through the camera's work.
        ControllerLights? controllerLights = null;
        if (lights is not null)
        {
            Turn = new LightsTurn(lights.Driver, calls, States, TurnLogger);
            var scenes = new SceneReads(camera, Work, calls, range, ScenesLogger);
            controllerLights = new ControllerLights(Turn, scenes, Register, LightsLogger);
        }

        var actions = new ControllerActions(Register, Queue, options, Clock, controllerLights);
        var evidence = new PresenceEvidence(Register);
        var presenceOptions = Options.Create(presence ?? new PresenceOptions());
        var sampler = new PresenceSampler(
            Presence, evidence, calls, OpenPace.CreateSigns(), Register, States, Queue, options, presenceOptions,
            SamplerClock, SamplerLogger);
        var reader = new FlowReader(Flow, Queue, Clock, tries, FlowLogger);
        _controller = new CameraController(
            Signal, States, Ledger, Register, Queue, actions, Ongoing, sampler, reader, Logger);
    }

    /// <summary>
    /// The controller and everything it reads on this camera, or the pretend one, fitted with lights qualified on the
    /// rig's clock, ok or locked out, not yet started.
    /// </summary>
    public static async Task<ControllerRig> WithLightsAsync(ICamera? camera = null, bool lockedOut = false)
    {
        var clock = new FakeTimeProvider(NineAtNight);
        var lights = await RigLights.QualifiedAsync(clock, lockedOut);
        return new ControllerRig(camera ?? new PretendCamera(), clock, lights);
    }

    /// <summary>
    /// The controller's lights a second time, over the rig's own turn, camera, register and loggers, entered by the
    /// test alone, so it can hand them a ticket of its own and await the work they hand back.
    /// </summary>
    public ControllerLights LightsOutsideTheController()
    {
        var calls = new PartCalls(Register, Overdue, camera: null);
        var scenes = new SceneReads(Camera, Work, calls, Options.Create(new CameraOptions()), ScenesLogger);
        return new ControllerLights(Turn!, scenes, Register, LightsLogger);
    }

    /// <summary>The lights fitted, or none.</summary>
    public RigLights? Lights { get; }

    /// <summary>The lights' one turn, when lights are fitted.</summary>
    public LightsTurn? Turn { get; }

    /// <summary>What the lights' turn logged.</summary>
    public RecordingLogger<LightsTurn> TurnLogger { get; } = new();

    /// <summary>What the scene reads logged.</summary>
    public RecordingLogger<SceneReads> ScenesLogger { get; } = new();

    /// <summary>What the controller's lights logged.</summary>
    public RecordingLogger<ControllerLights> LightsLogger { get; } = new();

    /// <summary>The clock, at nine at night when a test starts.</summary>
    public FakeTimeProvider Clock { get; }

    /// <summary>
    /// The same clock as the presence sampler reads it; a sampler of a test's own over this rig's sensors takes it too.
    /// </summary>
    public SamplerClock SamplerClock { get; }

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

    /// <summary>What the ledger logged.</summary>
    public RecordingLogger<EventLedger> LedgerLogger { get; } = new();

    /// <summary>The newest event the ledger opened, as the health page tells it.</summary>
    public NewestEvent NewestEvent { get; } = new();

    /// <summary>Each part's health.</summary>
    public HealthRegister Register { get; }

    /// <summary>What the controller logged.</summary>
    public RecordingLogger<CameraController> Logger { get; } = new();

    /// <summary>The controller's ongoing work, so a test can wait for its end.</summary>
    public OngoingWork Ongoing { get; }

    /// <summary>What the controller's ongoing work logged.</summary>
    public RecordingLogger<OngoingWork> WorkLogger { get; } = new();

    /// <summary>What the flow reader logged.</summary>
    public RecordingLogger<FlowReader> FlowLogger { get; } = new();

    /// <summary>What the presence sampler logged.</summary>
    public RecordingLogger<PresenceSampler> SamplerLogger { get; } = new();

    /// <summary>The calls with a deadline, which every caller of the rig shares, as the service's do.</summary>
    public OverdueCalls Overdue { get; }

    /// <summary>What the calls with a deadline logged.</summary>
    public RecordingLogger<OverdueCalls> OverdueLogger { get; } = new();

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

    /// <summary>
    /// The sensors read this for this long, a sample period at a time, each reading waited for before the next.
    /// </summary>
    public async Task ReadForAsync(PresenceReading reading, TimeSpan time)
    {
        for (var passed = TimeSpan.Zero; passed < time; passed += Tick)
            await ReadOnceAsync(reading);
    }

    /// <summary>
    /// One sample period passes, in which the sensors read this, and it waits until the sampler is through with that
    /// reading. What it changed is queued by then, so a <see cref="SettleAsync"/> after it covers it.
    /// </summary>
    public async Task ReadOnceAsync(PresenceReading reading)
    {
        await UntilTimersRanAsync(Clock);
        Presence.Sense(reading);
        var taken = Presence.Taken;
        Clock.Advance(Tick);

        // It yields instead of sleeping, since some minutes are hundreds of readings.
        var waited = Stopwatch.StartNew();
        while (Presence.Taken == taken || SamplerClock.RoundsEnded < Presence.Taken)
        {
            Assert.That(waited.Elapsed, Is.LessThan(Patience), "The sampler never got through the next reading.");
            await Task.Yield();
        }
    }

    /// <summary>
    /// Waits until this clock is through with the timer it was running, on whichever thread. A move of the clock
    /// while a periodic timer's callback still runs gives that timer no tick, so a test that moves it once and waits
    /// for what the tick does would wait for ever.
    /// </summary>
    public static async Task UntilTimersRanAsync(TimeProvider clock)
    {
        // A timer due at once is run by whoever is running the clock's timers, once it is done with the one before.
        var ran = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var timer = clock.CreateTimer(_ => ran.TrySetResult(), null, TimeSpan.Zero, Timeout.InfiniteTimeSpan);
        await ran.Task.WaitAsync(Patience);
    }

    /// <summary>Waits until the controller has taken everything queued so far, without the clock moving.</summary>
    public Task SettleAsync() =>
        UntilAsync(QueueALateInput(Queue, States, Logger), "The controller's word on the late input");

    /// <summary>
    /// Queues an input that changes nothing, and answers what tells whether the controller, which writes to this
    /// logger, has come to it. By then it has taken everything queued before it.
    /// </summary>
    public static Func<bool> QueueALateInput(
        ControlQueue queue, CameraStates states, RecordingLogger<CameraController> logger)
    {
        // No state has this generation, so the controller drops the input and says so.
        var dropped = DroppedInputsIn(logger);
        var neverCurrent = states.Ticket with { Generation = 0 };
        queue.Write(new ControlInput.Made(StateInput.PartsReady(afterFirstCheck: true), neverCurrent));
        return () => DroppedInputsIn(logger) > dropped;
    }

    /// <summary>How many inputs the controller has dropped as made in another state.</summary>
    private static int DroppedInputsIn(RecordingLogger<CameraController> logger) =>
        logger.Lines.Count(line => line.Text.Contains("was made in the camera's state"));

    /// <summary>The sensors read this from now on, and time passes until the camera reaches this state.</summary>
    public Task<TimeSpan> SenseUntilAsync(PresenceReading reading, OperatingState state)
    {
        Presence.Sense(reading);
        return PassTimeUntilAsync(state, TimeSpan.FromSeconds(60));
    }

    /// <summary>Someone is sensed, and the new event that wakes the camera is its id.</summary>
    public async Task<DeviceEventId> WakeAsync(PresenceReading reading)
    {
        var before = Ledger.Driving;
        Presence.Sense(reading);
        // The state turns before the ledger lets a visit go or opens the next, so time passes until a new event is
        // there.
        await PassTimeUntilAsync(() => IsWokenSince(before), "The wake's event", TimeSpan.FromSeconds(60));
        return Ledger.Driving!.Value;
    }

    /// <summary>
    /// Someone is sensed by the radar, told to the controller as its sampler would without the clock moving, and the
    /// new event that wakes the camera is its id.
    /// </summary>
    public async Task<DeviceEventId> WakeAsync()
    {
        var before = Ledger.Driving;
        // Its visit is the first, as the edges number the first real one.
        var sighting = new Sighting(Clock.GetUtcNow(), [DevicePart.Radar], Visit: 1);
        Queue.Write(new ControlInput.Sensed(PresenceChange.Sensed, States.Ticket, sighting));
        // The state turns before the ledger lets a visit go or opens the next, so this waits until a new event is
        // there.
        await UntilAsync(() => IsWokenSince(before), "The wake's event");
        return Ledger.Driving!.Value;
    }

    /// <summary>
    /// Whether the camera is in Detection on an event other than the one it drove before: a visit still ending leaves
    /// its old event in the ledger for a moment after the state has turned.
    /// </summary>
    private bool IsWokenSince(DeviceEventId? before) =>
        States.Current == OperatingState.Detection && Ledger.Driving is { } id && id != before;

    /// <summary>The board accepts this event, and the camera verifies it.</summary>
    public async Task AcceptAsync(DeviceEventId visit)
    {
        Flow.Send(new FlowInput.EventOutcome(visit, Area, OutcomeKind.Accepted));
        await UntilAsync(OperatingState.Verification);
    }

    /// <summary>
    /// Someone is sensed and their event accepted, so the camera verifies it; answers the event's id.
    /// </summary>
    public async Task<DeviceEventId> VerifyAsync()
    {
        var visit = await WakeAsync();
        await AcceptAsync(visit);
        return visit;
    }

    /// <summary>
    /// The event isn't confirmed, so the camera recovers, and its clear period ends as its timer would say without
    /// the clock moving, so it watches again.
    /// </summary>
    public async Task WatchAgainAsync(DeviceEventId visit)
    {
        Flow.Send(new FlowInput.EventOutcome(visit, Area, OutcomeKind.NotConfirmed));
        await UntilAsync(OperatingState.Recovery);
        Queue.Write(new ControlInput.Made(StateInput.ClearPeriodEnded(), States.Ticket));
        await UntilAsync(OperatingState.Watching);
    }

    /// <summary>Stops the controller and lets go of what it held.</summary>
    public async ValueTask DisposeAsync()
    {
        await _controller.StopAsync(CancellationToken.None);
        _controller.Dispose();
        States.Dispose();
        _frames.Dispose();
        if (Lights is not null)
            await Lights.DisposeAsync();
    }
}
