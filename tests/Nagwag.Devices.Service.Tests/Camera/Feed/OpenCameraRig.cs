using LouisAgent.Choices;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Camera.Pace;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.TimedOut;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Camera.Cooling;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Frames.Strip;
using Nagwag.Devices.Service.Tests.Gate.Failures;
using Nagwag.Devices.Service.Tests.Tools.Fakes;
using Nagwag.Devices.Service.Tools;
using Nagwag.Testing.Clocks;

namespace Nagwag.Devices.Service.Tests.Camera.Feed;

/// <summary>
/// The camera's tools over MCP, on the real driver over a camera that rests or is kept open: the pretend feed and the
/// pretend single stills, on a clock that moves only when a test moves it. The camera has qualified and rests, in
/// Detection. The turning tools are served over it too, though it has no motors, so a turn can be asked beside a
/// picture.
/// </summary>
internal sealed class OpenCameraRig : IAsyncDisposable
{
    /// <summary>How far apart the pretend feed's pictures are.</summary>
    public static readonly TimeSpan Pace = TimeSpan.FromMilliseconds(500);

    /// <summary>How long real time is given for something the test has already decided to happen.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>How far apart the readings of the Pi's chip are.</summary>
    private static readonly TimeSpan PiRound = TimeSpan.FromSeconds(10);

    private static readonly AimReach Ranges = new(new AngleRange(-35, 35), new AngleRange(-35, 35));
    private static readonly FrameAddress Address = new("gate-camera");
    private static readonly CameraOptions Settings = new();

    private readonly RecordingLogs _logs = new();
    private readonly ILoggerFactory _logging;
    private readonly CameraHeat _heat;
    private readonly ITimer _piRounds;
    private InMemoryMcp _mcp = null!;

    // The Pi's chip is cool until a test says otherwise, or the camera would never open.
    private double _piCelsius = 40;

    /// <summary>The parts, not yet started, whose lines are all kept in one place.</summary>
    private OpenCameraRig()
    {
        _logging = LoggerFactory.Create(logging => logging.AddProvider(_logs));
        Port = new HeldEndFeedPort(Clock);
        _heat = new CameraHeat(HeatLimits.Highest, Clock);
        ReadThePi();
        _piRounds = Clock.CreateTimer(_ => ReadThePi(), null, PiRound, PiRound);
        Hardware = new FedCameraHardware(Port, Stills, _heat, FeedLimits.Provisional, Clock);
        Driver = new CameraDriver(Hardware, QuietWatch.BuildOver(_heat),
            new CameraLog(_logging.CreateLogger<CameraLog>()), Clock);
        Frames = new FrameStore(FrameLimits.Default, Clock);
        States = new CameraStates(Clock);
        HealthRegister.Source[] sources =
        [
            new(Driver, ICamera.FixedParts),
            new(Frames, [DevicePart.FrameStore])
        ];
        Register = new HealthRegister(DeviceProfile.FixedCamera, sources, _logging.CreateLogger<HealthRegister>());
    }

    /// <summary>The clock everything here is on.</summary>
    public DeadlineClock Clock { get; } = new(new DateTimeOffset(2026, 12, 27, 21, 0, 0, TimeSpan.Zero));

    /// <summary>The open camera's port.</summary>
    public HeldEndFeedPort Port { get; }

    /// <summary>The pretend single stills.</summary>
    public PretendCameraHardware Stills { get; } = new();

    /// <summary>The camera, at rest until a test opens it.</summary>
    public FedCameraHardware Hardware { get; }

    /// <summary>The camera's driver over it.</summary>
    public CameraDriver Driver { get; }

    /// <summary>The pictures kept.</summary>
    public FrameStore Frames { get; }

    /// <summary>The camera's state.</summary>
    public CameraStates States { get; }

    /// <summary>Each part's health.</summary>
    public HealthRegister Register { get; }

    /// <summary>What the register says of the camera's module now.</summary>
    public PartHealth Module => Register.Parts.Single(health => health.Part == DevicePart.CameraModule);

    /// <summary>How many callers have begun to wait on the open camera so far.</summary>
    public int CallersWaited => Clock.CountSet(FeedLimits.Provisional.LongestWait);

    /// <summary>A resting camera, qualified by its proof's one opening, its tools behind the real gate.</summary>
    public static Task<OpenCameraRig> AtRestAsync() => StartAsync(gated: true);

    /// <summary>The same with no gate, every call let in, so what the camera itself refuses is heard.</summary>
    public static Task<OpenCameraRig> UngatedAsync() => StartAsync(gated: false);

    /// <summary>
    /// Every line the gate, the register, the watch over the calls and the camera's driver wrote, once the driver's
    /// every note so far is among them.
    /// </summary>
    public async Task<IReadOnlyList<LogEntry>> ReadLogAsync()
    {
        await Driver.NotesWritten.WaitAsync(Patience);
        return _logs.Entries;
    }

    /// <summary>The Pi's chip is this warm from now on, and is read as such at once.</summary>
    public void WarmThePi(double celsius)
    {
        _piCelsius = celsius;
        ReadThePi();
    }

    /// <summary>Opens the camera to stay open, and gives its feed.</summary>
    public async Task<PretendCameraFeed> OpenAsync()
    {
        var opening = Hardware.OpenAsync(CancellationToken.None);
        var feed = await Port.OpenedAsync(2).WaitAsync(Patience);
        Clock.Advance(Pace);
        await opening.WaitAsync(Patience);
        await DealtWithAsync(1);
        return feed;
    }

    /// <summary>Waits until the newest feed's reader has dealt with this many pictures.</summary>
    public Task DealtWithAsync(int pictures) =>
        ControllerRig.UntilAsync(() => Port.HasDealtWith(pictures), $"Picture {pictures}'s reading");

    /// <summary>Waits until more callers than this have begun to wait on the open camera.</summary>
    public Task AnotherCallerWaitsAsync(int before) =>
        ControllerRig.UntilAsync(() => CallersWaited > before, "The caller's wait on the open camera");

    /// <summary>Nobody is there any more, and the camera goes back to Watching by way of Recovery.</summary>
    public void GoToWatching()
    {
        States.TryChange(StateInput.PresenceGone(drivingEventAccepted: false), out _);
        States.TryChange(StateInput.ClearPeriodEnded(), out _);
        Assert.That(States.Current, Is.EqualTo(OperatingState.Watching), "the rig didn't reach Watching");
    }

    /// <summary>The Eye notices somebody, and the camera goes from Watching to Detection.</summary>
    public void Notice()
    {
        States.TryChange(StateInput.PresenceSensed(isNewVisit: true), out _);
        Assert.That(States.Current, Is.EqualTo(OperatingState.Detection), "the rig didn't reach Detection");
    }

    /// <summary>Asks for a picture over MCP; a call that never answers fails the test.</summary>
    public async Task<CallToolResult> CaptureAsync() =>
        await _mcp.Client.CallToolAsync(DeviceTool.CameraCaptureFrame.Wire()).AsTask().WaitAsync(Patience);

    /// <summary>Asks for a pan over MCP; a call that never answers fails the test.</summary>
    public async Task<CallToolResult> PanAsync(int degrees)
    {
        var arguments = new Dictionary<string, object?> { ["degrees"] = degrees };
        var call = _mcp.Client.CallToolAsync(DeviceTool.CameraSetPan.Wire(), arguments).AsTask();
        return await call.WaitAsync(Patience);
    }

    /// <summary>The bytes the link of this answer reads.</summary>
    public async Task<byte[]> ReadAsync(CallToolResult picture)
    {
        var link = picture.Content.OfType<ResourceLinkBlock>().Single();
        var read = await _mcp.Client.ReadResourceAsync(link.Uri);
        return ((BlobResourceContents)read.Contents.Single()).DecodedData.ToArray();
    }

    /// <summary>Lets held programs end, stops the server and the camera, and lets the rest go.</summary>
    public async ValueTask DisposeAsync()
    {
        Port.LetEndsGo();
        await _mcp.DisposeAsync();
        await Hardware.CloseAsync().WaitAsync(Patience);
        await _piRounds.DisposeAsync();
        Frames.Dispose();
        States.Dispose();
        _logging.Dispose();
    }

    /// <summary>Qualifies the camera, serves its tools, and brings the device to Detection.</summary>
    private static async Task<OpenCameraRig> StartAsync(bool gated)
    {
        var rig = new OpenCameraRig();
        var qualifying = rig.Driver.QualifyAsync(CancellationToken.None);
        await rig.Port.OpenedAsync(1).WaitAsync(Patience);
        rig.Clock.Advance(Pace);
        await qualifying.WaitAsync(Patience);
        await rig.Register.RefreshAsync(CancellationToken.None);

        rig.States.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);
        rig.Notice();

        await rig.ServeAsync(gated ? rig.Gate() : Admitting.Now(rig.States));
        return rig;
    }

    /// <summary>Tells the camera's heat how warm the Pi's chip is now, as one round of its watch.</summary>
    private void ReadThePi()
    {
        _heat.JudgePi(new PiTemperature(_piCelsius, Clock.GetTimestamp()));
        _heat.HearOfARoundsEnd();
    }

    /// <summary>The real gate in front of the tools, with the camera's own permissions.</summary>
    private Action<McpRequestFilters> Gate()
    {
        var gate = new ToolGate(States, CallPermissions.Camera, Register, _logging.CreateLogger<ToolGate>());
        return filters => filters.CallToolFilters.Add(gate.Guard);
    }

    /// <summary>Serves the camera's tools and pictures behind these filters.</summary>
    private async Task ServeAsync(Action<McpRequestFilters> filters)
    {
        var overdue = new OverdueCalls(Clock, _logging.CreateLogger<OverdueCalls>());
        var calls = new PartCalls(Register, overdue, camera: Driver);
        var work = new CameraWork(States, Clock);
        var head = new HeadTools(Ranges, Driver, work, calls, Settings.AimDeadline);
        var pace = new CallersPace(Driver, Clock);
        var tools = new CameraTools(Driver, Frames, Address, work, calls, pace, Settings.CaptureDeadline, turns: true,
            PictureRequest.Usual, FrameStripRig.CreateWordless());
        _mcp = await InMemoryMcp.StartAsync([.. head.ServerTools, .. tools.ServerTools],
            [new FrameResource(Frames, Address)], filters: filters);
    }
}
