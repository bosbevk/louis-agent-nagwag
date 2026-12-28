using LouisAgent.Choices;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Control.Lights;
using Nagwag.Devices.Service.Control.Work;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Health.TimedOut;
using Nagwag.Devices.Service.Hosting.Qualification;
using Nagwag.Devices.Service.Hosting.Stopping;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.Presence;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Camera.Pace;
using Nagwag.Devices.Service.Tests.Frames.Strip;
using Nagwag.Devices.Service.Tests.Tools.Fakes;
using Nagwag.Devices.Service.Tools;

namespace Nagwag.Devices.Service.Tests.Camera;

/// <summary>
/// Every caller of a camera stuck on its port, put together by hand over one register, one way to the drivers and a
/// pretend presence sensor, on a clock that moves only when a test moves it, with every setting at its default.
/// </summary>
internal sealed class HangingCameraRig : IAsyncDisposable
{
    /// <summary>The angle each aim asks for, inside the camera's ranges.</summary>
    private const int Degrees = 5;

    /// <summary>The camera's settings at their defaults, its ranges and its deadlines.</summary>
    private static readonly CameraOptions DefaultSettings = new();

    private readonly FrameStore _frames;
    private readonly InMemoryMcp _mcp;

    /// <summary>The rig around its parts and the camera's tools, served to a client.</summary>
    private HangingCameraRig(Parts parts, InMemoryMcp mcp)
    {
        Clock = parts.Clock;
        Camera = parts.Camera;
        _frames = parts.Frames;
        States = parts.States;
        Work = parts.Work;
        Register = parts.Register;
        Calls = parts.Calls;
        _mcp = mcp;
    }

    /// <summary>The clock the whole rig runs on.</summary>
    public FakeTimeProvider Clock { get; }

    /// <summary>The camera, answering until the test holds it.</summary>
    public HangingCamera Camera { get; }

    /// <summary>The pretend radar and heat sensor, which never hang.</summary>
    public PretendPresenceSensor Presence { get; } = new();

    /// <summary>The camera's state, Boot throughout, whose ticket every caller takes the camera under.</summary>
    public CameraStates States { get; }

    /// <summary>What the camera is busy with, which every caller shares.</summary>
    public CameraWork Work { get; }

    /// <summary>Each part's health.</summary>
    public HealthRegister Register { get; }

    /// <summary>The one way to the drivers, which every caller shares.</summary>
    public PartCalls Calls { get; }

    /// <summary>A rig whose camera answers, its tools served and a client connected to them.</summary>
    public static async Task<HangingCameraRig> StartAsync()
    {
        var parts = Parts.Create();

        // The tools as the service's factory makes them, from the settings' ranges and deadlines.
        var head = new HeadTools(DefaultSettings.Within(parts.Camera.Reach), parts.Camera, parts.Work, parts.Calls,
            DefaultSettings.AimDeadline);
        var tools = new CameraTools(parts.Camera, parts.Frames, new FrameAddress("camera"), parts.Work, parts.Calls,
            OpenPace.Create(), DefaultSettings.CaptureDeadline, turns: true, PictureRequest.Usual,
            FrameStripRig.CreateWordless());
        var mcp = await InMemoryMcp.StartAsync([.. head.ServerTools, .. tools.ServerTools], [],
            filters: Admitting.Now(parts.States));
        return new HangingCameraRig(parts, mcp);
    }

    /// <summary>A caller asks for a picture through the camera's tool, and may cancel the call.</summary>
    public Task CaptureAsync(CancellationToken cancellationToken) =>
        _mcp.Client.CallToolAsync(DeviceTool.CameraCaptureFrame.Wire(), cancellationToken: cancellationToken).AsTask();

    /// <summary>A caller pans the camera through its tool, and may cancel the call.</summary>
    public Task AimAsync(CancellationToken cancellationToken)
    {
        var arguments = new Dictionary<string, object?> { ["degrees"] = Degrees };
        return _mcp.Client.CallToolAsync(DeviceTool.CameraSetPan.Wire(), arguments,
            cancellationToken: cancellationToken).AsTask();
    }

    /// <summary>
    /// The controller reads the scene's light, waiting for as long as the read takes, until the service's stop, which
    /// this token stands for, ends both the wait and the read.
    /// </summary>
    public Task ReadSceneAsync(CancellationToken stoppingToken)
    {
        var scenes = new SceneReads(Camera, Work, Calls, Options.Create(DefaultSettings),
            NullLogger<SceneReads>.Instance);
        return scenes.ReadAsync(States.Ticket, stoppingToken, stoppingToken);
    }

    /// <summary>The controller turns the head, until the service's stop, which this token stands for.</summary>
    public Task TurnAsync(CancellationToken stoppingToken)
    {
        var head = new HeadTurns(Camera, Work, Calls, Options.Create(DefaultSettings));
        return head.AimAtAsync(new AimAngles(Degrees, 0), States.Ticket, stoppingToken);
    }

    /// <summary>Whether a caller's capture would find the camera free now; one that does frees it again.</summary>
    public bool CameraIsFree()
    {
        if (!Work.TryTake(CameraJob.Capture, States.Ticket, CancellationToken.None, out var joined, out _))
            return false;

        joined.Dispose();
        Work.Free();
        return true;
    }

    /// <summary>The start qualifies the camera.</summary>
    public Task QualifyAsync() => Qualification().RunAsync(CancellationToken.None);

    /// <summary>The device's own stop ends the camera's work.</summary>
    public Task StopAsync()
    {
        StoppingDriver[] drivers = [new(Camera, ICamera.Parts)];
        var stop = new OrderlyStop(NoLights(), null, drivers, Qualification(), Calls, Register,
            Options.Create(new OrderlyStopOptions()), Clock, NullLogger<OrderlyStop>.Instance);
        return stop.RunAsync();
    }

    /// <summary>The service reads the radar and the heat sensor within the presence read's deadline.</summary>
    public Task<PresenceReading> ReadPresenceAsync() =>
        Calls.RunAsync(IPresenceSensor.Parts, Presence.ReadAsync, new PresenceOptions().ReadDeadline,
            CallerRelease.OnCancellation, CancellationToken.None);

    /// <summary>Lets every held call go, closes the client, then lets go of the store and the state.</summary>
    public async ValueTask DisposeAsync()
    {
        Camera.Calls.LetGo();
        await _mcp.DisposeAsync();
        _frames.Dispose();
        States.Dispose();
    }

    /// <summary>The start's qualification of the camera alone, within the default deadline.</summary>
    private StartupQualification Qualification() =>
        new([new QualifyingDriver(Camera, ICamera.Parts)], Calls, Register, NoLights(),
            Options.Create(new QualificationOptions()), Clock, NullLogger<StartupQualification>.Instance);

    /// <summary>The inhibit of a device with no lights, which holds nothing.</summary>
    private LightsInhibit NoLights() => new(null, Calls, Clock);

    /// <summary>What the rig is made of, made before the tools that are served over them.</summary>
    private sealed record Parts(
        FakeTimeProvider Clock,
        HangingCamera Camera,
        FrameStore Frames,
        CameraStates States,
        CameraWork Work,
        HealthRegister Register,
        PartCalls Calls)
    {
        /// <summary>
        /// A hanging camera, the pretend presence sensor and speaker and a frame store in one register, on a clock
        /// at nine at night. The camera's health check is held to its deadline over the same calls as every other
        /// caller, as the service fits it.
        /// </summary>
        public static Parts Create()
        {
            var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 22, 21, 0, 0, TimeSpan.Zero));
            var camera = new HangingCamera();
            var frames = new FrameStore(FrameLimits.Default, clock);
            var states = new CameraStates(clock);
            var overdue = new OverdueCalls(clock, NullLogger<OverdueCalls>.Instance);
            var checkDeadline = new HealthOptions().CheckDeadline;
            HealthRegister.Source[] sources =
            [
                new(new BoundedHealthCheck(camera, ICamera.Parts, overdue, checkDeadline), ICamera.Parts),
                new(frames, [DevicePart.FrameStore]),
                new(new PretendPresenceSensor(), IPresenceSensor.Parts),
                new(new PretendSpeaker(), [DevicePart.Speaker])
            ];
            var register = new HealthRegister(DeviceProfile.Camera, sources, NullLogger<HealthRegister>.Instance);
            var calls = new PartCalls(register, overdue, camera: null);
            return new Parts(clock, camera, frames, states, new CameraWork(states, clock), register, calls);
        }
    }
}
