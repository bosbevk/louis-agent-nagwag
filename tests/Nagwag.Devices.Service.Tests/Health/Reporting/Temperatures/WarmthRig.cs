using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Emulators.Board;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.Noticed;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Clocks;
using Nagwag.Devices.Service.Tests.Health.Fakes;

namespace Nagwag.Devices.Service.Tests.Health.Reporting.Temperatures;

/// <summary>
/// The device's health, served to a real client in memory over a pretend thermometer, on a clock the test moves and in
/// the state the test puts the camera in.
/// </summary>
internal sealed class WarmthRig : IAsyncDisposable
{
    /// <summary>When the rig's clock starts.</summary>
    public static readonly DateTimeOffset SixInTheEvening = new(2027, 1, 10, 18, 0, 0, TimeSpan.Zero);

    /// <summary>How long a test waits, in real time, for the server to answer.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>The parts a camera needs, all of them answered for by one driver.</summary>
    private static readonly DevicePart[] Parts =
    [
        DevicePart.CameraModule, DevicePart.HeadPosition, DevicePart.FrameStore, DevicePart.Radar,
        DevicePart.HeatSensor, DevicePart.Speaker
    ];

    private readonly CameraStates _states;
    private readonly InMemoryMcp _served;

    /// <summary>Keeps the server running while the client talks to it.</summary>
    private WarmthRig(SteppedClock clock, PretendPiThermometer thermometer, CameraStates states, HealthResource health,
        InMemoryMcp served)
    {
        Clock = clock;
        Thermometer = thermometer;
        Health = health;
        _states = states;
        _served = served;
    }

    /// <summary>The device's clock, whose time of day a test may make jump.</summary>
    public SteppedClock Clock { get; }

    /// <summary>The thermometer in the pretend Pi's chip.</summary>
    public PretendPiThermometer Thermometer { get; }

    /// <summary>The health as the server holds it, for a test that asks with no client in between.</summary>
    public HealthResource Health { get; }

    /// <summary>
    /// Serves the health of a camera in Boot, whose heat nobody watches unless the test brings one that does, on that
    /// one's clock.
    /// </summary>
    public static async Task<WarmthRig> ServedAsync(SteppedClock? clock = null, IReportsWarmth? camera = null)
    {
        if (clock is null)
        {
            clock = new SteppedClock();
            clock.SetUtcNow(SixInTheEvening);
        }

        var thermometer = new PretendPiThermometer();
        var register = new HealthRegister(DeviceProfile.Camera,
            [new HealthRegister.Source(new FailingHealthDriver(Parts), Parts)], NullLogger<HealthRegister>.Instance);
        var states = new CameraStates(clock);
        var warmth = new EyeWarmth(camera, new PiTemperatureReader(thermometer, clock), clock);
        var health = new HealthResource(register, states, new NewestEvent(), [], SwitchState.Off, warmth);

        var served = await InMemoryMcp.StartAsync([], [health]);
        return new WarmthRig(clock, thermometer, states, health, served);
    }

    /// <summary>The health's own text, as the client got it.</summary>
    public async Task<string> ReadTextAsync()
    {
        var read = await _served.Client.ReadResourceAsync(HealthResource.Address).AsTask().WaitAsync(Patience);
        return ((TextResourceContents)read.Contents.Single()).Text;
    }

    /// <summary>What the health tells of the Pi's chip now.</summary>
    public async Task<PageWarmth?> ReadWarmthAsync() =>
        PageWarmth.ReadFrom(JsonElement.Parse(await ReadTextAsync()));

    /// <summary>Takes the camera from Boot to this state, by the way the table gives.</summary>
    public void Enter(OperatingState state)
    {
        foreach (var input in WayTo(state))
            Assert.That(_states.TryChange(input, out _), Is.True, $"{input.Kind} from {_states.Current}");
        Assert.That(_states.Current, Is.EqualTo(state), "The state the rig is in");
    }

    /// <summary>Closes the client and its server, and lets the camera's states go.</summary>
    public async ValueTask DisposeAsync()
    {
        await _served.DisposeAsync();
        _states.Dispose();
    }

    /// <summary>What happens to a camera in Boot until it is in this state.</summary>
    private static IEnumerable<StateInput> WayTo(OperatingState state) => state switch
    {
        OperatingState.Boot => [],
        OperatingState.Watching => [StateInput.PartsReady(afterFirstCheck: true)],
        OperatingState.Detection =>
            [.. WayTo(OperatingState.Watching), StateInput.PresenceSensed(isNewVisit: true)],
        OperatingState.Verification => [.. WayTo(OperatingState.Detection), StateInput.Accepted(forDrivingEvent: true)],
        OperatingState.Tracking =>
            [.. WayTo(OperatingState.Verification), StateInput.Confirmed(forDrivingEvent: true)],
        OperatingState.Interaction => [.. WayTo(OperatingState.Tracking), StateInput.TargetInZone()],
        OperatingState.Alert => [.. WayTo(OperatingState.Watching), StateInput.AlertRequested(isNewRequest: true)],
        OperatingState.Recovery =>
            [.. WayTo(OperatingState.Detection), StateInput.PresenceGone(drivingEventAccepted: false)],
        OperatingState.Fault => [.. WayTo(OperatingState.Watching), StateInput.RequiredLost(afterFirstCheck: true)],
        _ => throw new ArgumentOutOfRangeException(nameof(state), state, null)
    };
}
