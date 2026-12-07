using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Control.Events;
using Nagwag.Devices.Service.Control.Presence;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Guards;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Health;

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

    /// <summary>How far the clock moves at a time when a test lets time pass: one sample period.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(500);

    /// <summary>The parts a camera with no thermal sensor is given.</summary>
    private static readonly HashSet<DevicePart> Fitted =
    [
        DevicePart.CameraModule, DevicePart.FrameStore, DevicePart.HeadPosition, DevicePart.Radar,
        DevicePart.HeatSensor, DevicePart.Speaker
    ];

    private readonly FrameStore _frames;
    private readonly CameraController _controller;

    /// <summary>The controller and everything it reads, not yet started.</summary>
    public ControllerRig()
    {
        States = new CameraStates(Clock);
        _frames = new FrameStore(FrameLimits.Default, Clock);
        Register = new HealthRegister(DeviceProfile.Camera, Fitted, [Camera, _frames, Presence, new PretendSpeaker()]);
        Ledger = new EventLedger(Area, new ClosedRequests(), NullLogger<EventLedger>.Instance);

        var options = Options.Create(new ControllerOptions());
        var calls = new PartCalls(Register, NullLogger<PartCalls>.Instance);
        var actions = new ControllerActions(Register, Queue, options, Clock);
        var sampler = new PresenceSampler(Presence, calls, States, Queue, options, Clock);
        _controller = new CameraController(
            Signal, States, Ledger, Register, Queue, actions, sampler, Flow, Logger);
    }

    /// <summary>The clock, at nine at night when a test starts.</summary>
    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 12, 7, 21, 0, 0, TimeSpan.Zero));

    /// <summary>The pretend camera.</summary>
    public PretendCamera Camera { get; } = new();

    /// <summary>The pretend radar and heat sensor, sensing nobody until a test says.</summary>
    public PretendPresenceSensor Presence { get; } = new();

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

    /// <summary>Stops the controller and lets go of what it held.</summary>
    public async ValueTask DisposeAsync()
    {
        await _controller.StopAsync(CancellationToken.None);
        _controller.Dispose();
        States.Dispose();
        _frames.Dispose();
    }
}
