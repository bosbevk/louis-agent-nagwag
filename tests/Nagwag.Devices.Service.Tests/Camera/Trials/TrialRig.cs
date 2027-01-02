using System.Text.Json;
using LouisAgent.Choices;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Camera.Pace;
using Nagwag.Devices.Service.Camera.Trials;
using Nagwag.Devices.Service.Control.Lights;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Guards;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.Failures;
using Nagwag.Devices.Service.Health.TimedOut;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.Settings.Feed;
using Nagwag.Devices.Service.Settings.Retries;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Camera.Cooling;
using Nagwag.Devices.Service.Tests.Camera.Cooling.Rigs;
using Nagwag.Devices.Service.Tests.Camera.Pace;
using Nagwag.Devices.Service.Tests.Frames.Strip;
using Nagwag.Devices.Service.Tests.Health.Fakes;
using Nagwag.Devices.Service.Tests.Health.Reporting;
using Nagwag.Devices.Service.Tests.Tools.Fakes;
using Nagwag.Devices.Service.Tools;

namespace Nagwag.Devices.Service.Tests.Camera.Trials;

/// <summary>
/// The trials' runner beside a real camera's driver over the pretend hardware and a cool Pi, on a clock that moves only
/// when a test moves it. Nothing else runs: the test sets the device's state, and only it and the runner ask for a
/// health check.
/// </summary>
internal sealed class TrialRig : IDisposable
{
    /// <summary>How long the camera rests after a failure before a trial is due.</summary>
    public static readonly TimeSpan Rest = TimeSpan.FromSeconds(30);

    /// <summary>How long a test waits, in real time, for what must come.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>How long a test waits, in real time, before it says that nothing came.</summary>
    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(150);

    /// <summary>How often the runner looks.</summary>
    private static readonly TimeSpan Look = TimeSpan.FromSeconds(1);

    /// <summary>The camera's settings at their defaults, its deadlines among them.</summary>
    private static readonly CameraOptions DefaultSettings = new();

    private readonly CameraHeat _heat;
    private readonly CoolPi _pi;
    private readonly PartCalls _calls;
    private readonly StartupSignal _signal = new();
    private readonly CameraStates _states;
    private CameraTools? _tools;

    /// <summary>A camera nobody has qualified yet, in Boot, with the runner not started.</summary>
    private TrialRig()
    {
        // A quiet watch sets no timer on this clock, so none of its own is ever taken for the runner's. The Pi's one is
        // made here, before any other.
        var heat = new CameraHeat(HeatLimits.Highest, Clock);
        _heat = heat;
        _pi = new CoolPi(heat, Clock);
        Driver = new CameraDriver(Hardware, QuietWatch.BuildOver(heat), new CameraLog(NullLogger<CameraLog>.Instance),
            Clock);
        Trials = new CountedTrials(Driver);
        Frames = new FrameStore(FrameLimits.Default, Clock);
        _states = new CameraStates(Clock);
        Work = new CameraWork(_states, Clock);

        // The driver answers for its own health, with no deadline round it, so a check always reads what it holds.
        HealthRegister.Source[] sources =
        [
            new(Driver, ICamera.FixedParts),
            new(Frames, [DevicePart.FrameStore]),
            new(new PretendPresenceSensor(), IPresenceSensor.Parts),
            new(new PretendSpeaker(), [DevicePart.Speaker])
        ];
        Register = new HealthRegister(DeviceProfile.FixedCamera, sources, NullLogger<HealthRegister>.Instance);
        _calls = new PartCalls(Register, new OverdueCalls(Clock, NullLogger<OverdueCalls>.Instance), Driver);
    }

    /// <summary>The time a trial has before its caller is let go.</summary>
    public static TimeSpan Deadline => DefaultSettings.CaptureDeadline;

    /// <summary>The clock everything runs on.</summary>
    public WatchedClock Clock { get; } = new();

    /// <summary>The pretend camera module, which a test fails, mends and holds.</summary>
    public PretendCameraHardware Hardware { get; } = new();

    /// <summary>The camera's own driver.</summary>
    public CameraDriver Driver { get; }

    /// <summary>The runner's retry settings: the defaults, unless a test sets others before it starts.</summary>
    public RetriesOptions Retries { get; set; } = new();

    /// <summary>The picture tools' pace for callers: none, unless a test sets one before its first call.</summary>
    public CallersPace Pace { get; set; } = OpenPace.Create();

    /// <summary>The driver's trials as the runner asks for them, counted.</summary>
    public CountedTrials Trials { get; }

    /// <summary>What the camera is busy with.</summary>
    public CameraWork Work { get; }

    /// <summary>Each part's health.</summary>
    public HealthRegister Register { get; }

    /// <summary>The pictures that were kept.</summary>
    public FrameStore Frames { get; }

    /// <summary>What the gate wrote to the log.</summary>
    public RecordingLogger<ToolGate> GateLog { get; } = new();

    /// <summary>What the runner wrote to the log.</summary>
    public RecordingLogger<CameraTrials> Logger { get; } = new();

    /// <summary>The runner, once it is started.</summary>
    public CameraTrials Runner { get; private set; } = null!;

    /// <summary>The ticket of the device's state now.</summary>
    public StateTicket Ticket => _states.Ticket;

    /// <summary>What the register says of the camera's module.</summary>
    public PartHealth Module => Register.Parts.Single(health => health.Part == DevicePart.CameraModule);

    /// <summary>
    /// A camera that qualified, so the register has its module ok and no trial is owed. The device is still in Boot and
    /// the runner not started.
    /// </summary>
    public static async Task<TrialRig> WorkingAsync()
    {
        var rig = new TrialRig();

        // The Pi and the picture store make a timer of their own each, counted here so none is taken for the runner's.
        Assert.That(await rig.Clock.NextTimerMadeAsync(Patience), Is.True, "the Pi's timer");
        Assert.That(await rig.Clock.NextTimerMadeAsync(Patience), Is.True, "the store's timer");
        await rig.Driver.QualifyAsync(CancellationToken.None);
        await rig.Register.RefreshAsync(CancellationToken.None);
        Assert.That(rig.Module.Condition, Is.EqualTo(PartCondition.Ok), "the module proved itself first");
        return rig;
    }

    /// <summary>
    /// A camera that qualified and then failed a picture, so the register has its module down and a trial is owed once
    /// it has rested. The device is still in Boot and the runner not started.
    /// </summary>
    public static async Task<TrialRig> BrokenAsync()
    {
        var rig = await WorkingAsync();
        rig.Hardware.Fail(CameraCause.ExitFailed);
        await Assert.ThatAsync(() => rig.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None),
            Throws.TypeOf<PartFailedException>());
        await rig.Register.RefreshAsync(CancellationToken.None);
        Assert.That(rig.Module, Is.EqualTo(Down(PartReason.HardwareFault)), "the module is down first");
        return rig;
    }

    /// <summary>The camera's module, down for this reason.</summary>
    public static PartHealth Down(PartReason reason) =>
        new(DevicePart.CameraModule, PartCondition.Unavailable, reason);

    /// <summary>Starts the runner on the driver's own trials, and opens the start's signal.</summary>
    public Task StartAsync() => StartAsync(Trials);

    /// <summary>Starts the runner on this camera's trials, or on none, and opens the start's signal.</summary>
    public async Task StartAsync(IProvesAgain? camera)
    {
        var deadline = new TrialDeadline(canStayOpen: false, Options.Create(DefaultSettings),
            Options.Create(new CameraFeedOptions()));
        Runner = new CameraTrials(camera, Work, _states, _calls, Register, deadline, Options.Create(Retries), Clock,
            _signal, Logger);
        await Runner.StartAsync(CancellationToken.None);
        _signal.Open();

        // The clock is never moved before the runner's own timer is there to be moved.
        if (camera is not null)
            Assert.That(await Clock.NextTimerMadeAsync(Patience), Is.True, "the runner began to look");
    }

    /// <summary>Brings the device from Boot, or from one of these, to this state.</summary>
    public void Enter(OperatingState state)
    {
        StateInput[] inputs = state switch
        {
            OperatingState.Boot => [],
            OperatingState.Watching => [StateInput.PartsReady(afterFirstCheck: true)],
            OperatingState.Alert =>
            [
                StateInput.PartsReady(afterFirstCheck: true), StateInput.AlertRequested(isNewRequest: true)
            ],
            OperatingState.Fault => [StateInput.RequiredLost(afterFirstCheck: true)],
            _ => throw new ArgumentOutOfRangeException(nameof(state), state, null)
        };
        foreach (var input in inputs)
            _states.TryChange(input, out _);

        Assert.That(_states.Current, Is.EqualTo(state));
    }

    /// <summary>The watch over the camera's power sees that it is off, as once its program has gone.</summary>
    public void SeeTheCameraOff() => Driver.TakeRound(_heat.BeginLook(), CameraPowerStatus.Off);

    /// <summary>Ends Fault, as a health check that finds the parts working does.</summary>
    public void EndFault() => Assert.That(_states.TryChange(StateInput.FaultCleared(), out _), Is.True);

    /// <summary>Waits until this many trials have ended and the runner has freed the camera after the last.</summary>
    public async Task TrialsEndedAsync(int count)
    {
        await UntilAsync(() => Trials.Ended == count, $"The end of trial {count}");

        // The call round the trial ends a moment after it. A clock moved in between would make that call overdue.
        await UntilAsync(CameraIsFree, $"The camera freed after trial {count}");
    }

    /// <summary>Moves the clock one look on, and waits until the runner has asked whether a trial is due.</summary>
    public async Task LookAsync()
    {
        var before = Trials.Looks;
        Clock.Advance(Look);
        await UntilAsync(() => Trials.Looks > before, "The runner's next look");
    }

    /// <summary>Moves the clock two looks on, and waits a moment, for a test that says nothing came of them.</summary>
    public async Task PassTwoLooksAsync()
    {
        Clock.Advance(Look);
        await WaitAMomentAsync();
        Clock.Advance(Look);
        await WaitAMomentAsync();
    }

    /// <summary>A short real wait before a test says that nothing came, never a wait for what must come.</summary>
    public static Task WaitAMomentAsync() => Task.Delay(Moment);

    /// <summary>Waits, in real time and with the clock still, until this holds, or fails the test.</summary>
    public static Task UntilAsync(Func<bool> holds, string what) => Control.ControllerRig.UntilAsync(holds, what);

    /// <summary>Takes the camera for a caller's picture under the device's state now, as its tool does.</summary>
    public bool TryTakeTheCamera()
    {
        if (!Work.TryTake(CameraJob.Capture, Ticket, CancellationToken.None, out var joined, out _))
            return false;

        joined.Dispose();
        return true;
    }

    /// <summary>Whether a caller would find the camera free now; one that does frees it again.</summary>
    public bool CameraIsFree()
    {
        if (!TryTakeTheCamera())
            return false;

        Work.Free();
        return true;
    }

    /// <summary>
    /// What takes callers' pictures over the driver, past the gate and the tools, at this pace or at none.
    /// </summary>
    public CameraPictures CreatePictures(CallersPace? pace = null) =>
        new(Driver, Work, _calls, pace ?? OpenPace.Create(), Deadline, PictureRequest.Usual);

    /// <summary>
    /// Asks the picture tool itself for a picture, past the gate and under the ticket of the state now, and answers
    /// its words.
    /// </summary>
    public async Task<string> AskForAPictureAsync() =>
        WordsOf(await CallAsync(DeviceTool.CameraCaptureFrame, "{}", Admitting.Now(_states)));

    /// <summary>Asks the picture tool for a picture through the real gate, and answers its words.</summary>
    public async Task<string> AskAtTheGateAsync() => WordsOf(await CallAtTheGateAsync(DeviceTool.CameraCaptureFrame));

    /// <summary>Calls one of the picture tools through the real gate with these arguments.</summary>
    public Task<CallToolResult> CallAtTheGateAsync(DeviceTool tool, string arguments = "{}")
    {
        var gate = new ToolGate(_states, CallPermissions.Camera, Register, GateLog);
        return CallAsync(tool, arguments, filters => filters.CallToolFilters.Add(gate.Guard));
    }

    /// <summary>The words of an answer, all in one.</summary>
    public static string WordsOf(CallToolResult answer) =>
        string.Concat(answer.Content.OfType<TextContentBlock>().Select(block => block.Text));

    /// <summary>Calls one of the picture tools behind these filters.</summary>
    private async Task<CallToolResult> CallAsync(
        DeviceTool tool, string arguments, Action<McpRequestFilters> filters)
    {
        // One set of tools for every call, as on the device, so what one call leaves behind is seen by the next.
        _tools ??= new CameraTools(Driver, Frames, new FrameAddress("camera"), Work, _calls, Pace,
            DefaultSettings.CaptureDeadline, turns: true, PictureRequest.Usual, FrameStripRig.CreateWordless());
        await using var mcp = await InMemoryMcp.StartAsync(_tools.ServerTools, [], filters: filters);
        var sent = JsonSerializer.Deserialize<Dictionary<string, object?>>(arguments);
        return await mcp.Client.CallToolAsync(tool.Wire(), sent).AsTask().WaitAsync(Patience);
    }

    /// <summary>The Eye's own look at how lit the scene is, for the state the device is in now.</summary>
    public Task<SceneLight> LookAtTheLightAsync()
    {
        var looks = new SceneReads(Driver, Work, _calls, Options.Create(DefaultSettings),
            NullLogger<SceneReads>.Instance);
        return looks.ReadAsync(Ticket, CancellationToken.None, CancellationToken.None);
    }

    /// <summary>
    /// Makes this call of the driver's miss its deadline while its still is held, as a tool's or the controller's call
    /// would, and hands back the call itself, which a still that won't be called off keeps running.
    /// </summary>
    public async Task<Task> MissTheDeadlineAsync(HeldCapture held, Func<CancellationToken, Task> call)
    {
        Task running = Task.CompletedTask;
        var asked = _calls.RunAsync([DevicePart.CameraModule], token => running = call(token), Deadline,
            CallerRelease.WhenTheCallEnds, CancellationToken.None);
        await UntilAsync(() => held.Reached.IsCompleted, "The still");

        // The call's two timers, counted here so neither is taken for the runner's.
        Assert.That(await Clock.NextTimerMadeAsync(Patience), Is.True, "the call has a deadline");
        Assert.That(await Clock.NextTimerMadeAsync(Patience), Is.True, "the call's deadline is watched");
        Clock.Advance(Deadline);
        await Assert.ThatAsync(() => asked.WaitAsync(Patience), Throws.TypeOf<DriverTimedOutException>());
        Assert.That(Module, Is.EqualTo(Down(PartReason.DriverTimedOut)), "at the deadline");
        return running;
    }

    /// <summary>Ends the runner, and lets go of the store and the state.</summary>
    public void Dispose()
    {
        Runner?.Dispose();
        _pi.Dispose();
        Frames.Dispose();
        _states.Dispose();
    }
}
