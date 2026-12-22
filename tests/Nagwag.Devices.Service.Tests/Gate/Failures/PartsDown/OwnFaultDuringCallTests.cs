using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.GateLog;
using Nagwag.Devices.Service.Messages.GateLog.Holes;
using Nagwag.Devices.Service.Tests.Camera;
using Nagwag.Devices.Service.Tests.Health.TimedOut;
using Nagwag.Devices.Service.Tests.State;
using static Nagwag.Devices.Contract.Tools.DeviceTool;

namespace Nagwag.Devices.Service.Tests.Gate.Failures.PartsDown;

/// <summary>
/// The whole service, with a call whose own part's fault brings Fault and so ends the state the call was let in under.
/// Each call is held at its driver until that state has ended, the order in which the caller could be told to ask
/// again for nothing: it hears that the device failed it, and only a call whose need is still met is asked again.
/// </summary>
public class OwnFaultDuringCallTests
{
    private HangingCamera _camera = null!;
    private RecordingLogs _logs = null!;
    private CameraScenario _scenario = null!;

    /// <summary>A complete camera whose drivers a test can hold, with every log line kept, not yet started.</summary>
    [SetUp]
    public void SetUp()
    {
        _camera = new HangingCamera();
        _logs = new RecordingLogs();
        _scenario = CameraScenario.Logged(_camera, new PretendSpeaker(), _logs);
    }

    /// <summary>
    /// Lets every held call go, opens the camera again, which stays failed once it was let go with a fault, and stops
    /// the service.
    /// </summary>
    [TearDown]
    public async Task TearDown()
    {
        _camera.Calls.LetGo();
        _camera.Calls.Hold();
        _camera.Calls.LetGo();
        _scenario.Presence.Reads.LetGo();
        await _scenario.DisposeAsync();
        _logs.Dispose();
    }

    /// <summary>
    /// A picture or a pan whose own part fails, let go only once that fault has ended its state, is answered as failed
    /// and logged by the part's code.
    /// </summary>
    [TestCase(CameraCaptureFrame, DevicePart.CameraModule)]
    [TestCase(CameraSetPan, DevicePart.HeadPosition)]
    public async Task ACameraCallsOwnFault_ThatBringsFault_IsTheFixedFailure(DeviceTool tool, DevicePart part)
    {
        await _scenario.StartInAlertAsync();
        await UntilTheCameraIsFreeAsync();
        var alert = _scenario.States.Ticket;
        var calling = await CallHeldAtAsync(_camera.Calls, tool);

        _scenario.Register.MarkDown(part, PartReason.HardwareFault);
        await UntilAsync(() => alert.Lease.IsCancellationRequested, "The end of the state");
        _camera.Calls.LetGo(new PartFailedException(part, PartReason.HardwareFault));
        var result = await calling;

        AssertTheFixedFailure(tool, result, "hardware_fault");
    }

    /// <summary>
    /// Both presence sensors go down under a read that never answers, so only the end of its state lets the caller go,
    /// with nothing that names a part: it is answered as failed all the same, and logged by both sensors' codes.
    /// </summary>
    [Test]
    public async Task PresencesLastSensorDown_IsTheFixedFailure()
    {
        await _scenario.StartInAlertAsync();
        var calling = await CallHeldAtAsync(_scenario.Presence.Reads, MotionGetPresence);

        _scenario.Register.MarkDown(DevicePart.Radar, PartReason.NoResponse);
        _scenario.Register.MarkDown(DevicePart.HeatSensor, PartReason.BadReadings);
        var result = await calling;

        AssertTheFixedFailure(MotionGetPresence, result, "no_response, bad_readings");
    }

    /// <summary>
    /// One presence sensor goes down and then an alert ends the state: the other sensor can still answer, so the caller
    /// is told to ask again.
    /// </summary>
    [Test]
    public async Task OneSensorDown_AndAnAlertEndsTheState_IsAskedAgain()
    {
        await _scenario.StartWatchingAsync();
        var calling = await CallHeldAtAsync(_scenario.Presence.Reads, MotionGetPresence);

        _scenario.Register.MarkDown(DevicePart.Radar, PartReason.NoResponse);
        _scenario.Flow.Send(new FlowInput.AlertControl(AlertRequestId.New(), AlertControlKind.Request));
        var result = await calling;

        var cutOff = new CallCutOffHoles(MotionGetPresence.Wire(), OperatingState.Watching);
        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(MessageText.Template(GateToolMessage.StateChangedDuringCall)));
            Assert.That(GateLines(), Is.EqualTo([MessageText.Format(GateLogMessage.CallCutOff, cutOff)]));
        });
    }

    /// <summary>
    /// Takes pictures until one is answered, since the sweep that began while watching may still hold the camera for a
    /// moment after the state moved on.
    /// </summary>
    private async Task UntilTheCameraIsFreeAsync()
    {
        using var patience = new CancellationTokenSource(CameraScenario.Patience);
        while ((await CallAsync(CameraCaptureFrame)).IsError is true)
            await Task.Delay(TimeSpan.FromMilliseconds(5), patience.Token);
    }

    /// <summary>
    /// Holds this driver, calls the tool, and answers the call, still under way, once it has reached the driver.
    /// </summary>
    private async Task<Task<CallToolResult>> CallHeldAtAsync(DriverHold driver, DeviceTool tool)
    {
        driver.Hold();
        var before = driver.Reached;
        var calling = CallAsync(tool);
        await UntilAsync(() => driver.Reached > before, "The call at its driver");
        return calling;
    }

    /// <summary>Calls the tool as the brain would, with an angle for a pan, waited for in real time.</summary>
    private Task<CallToolResult> CallAsync(DeviceTool tool)
    {
        var arguments = new Dictionary<string, object?>();
        if (tool == CameraSetPan)
            arguments["degrees"] = 10;
        return _scenario.Client.CallToolAsync(tool.Wire(), arguments).AsTask().WaitAsync(CameraScenario.Patience);
    }

    /// <summary>
    /// The caller read the gate's one fixed failure, and the gate wrote one line, with these codes of the parts down.
    /// </summary>
    private void AssertTheFixedFailure(DeviceTool tool, CallToolResult result, string codes)
    {
        var partFailed = new ToolPartFailedHoles(tool.Wire(), codes);
        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(FixedFailure.TextFor(tool)));
            Assert.That(GateLines(), Is.EqualTo([MessageText.Format(GateLogMessage.ToolPartFailed, partFailed)]));
        });
    }

    /// <summary>The words of each line the gate itself logged.</summary>
    private List<string> GateLines() =>
        [.. _logs.Entries.Where(line => line.Category == typeof(ToolGate).FullName).Select(line => line.Text)];

    /// <summary>The words of a result, all in one.</summary>
    private static string TextOf(CallToolResult result) =>
        string.Concat(result.Content.OfType<TextContentBlock>().Select(block => block.Text));

    /// <summary>Waits, in real time, until this holds.</summary>
    private static async Task UntilAsync(Func<bool> holds, string what)
    {
        using var patience = new CancellationTokenSource(CameraScenario.Patience);
        while (!holds())
        {
            if (patience.IsCancellationRequested)
                Assert.Fail($"{what} never came.");
            await Task.Delay(TimeSpan.FromMilliseconds(5), CancellationToken.None);
        }
    }
}
