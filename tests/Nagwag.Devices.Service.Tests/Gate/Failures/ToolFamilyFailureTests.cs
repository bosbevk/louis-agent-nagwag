using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Gate.Failures;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.GateLog;
using Nagwag.Devices.Service.Messages.GateLog.Holes;
using Nagwag.Devices.Service.Tests.State;
using Nagwag.Devices.Service.Tests.Tools.Fakes;
using static Nagwag.Devices.Contract.Tools.DeviceTool;

namespace Nagwag.Devices.Service.Tests.Gate.Failures;

/// <summary>
/// The camera's, the sensors' and the speaker's tools, served whole, each failing in its driver: each caller reads the
/// one fixed message, the device's own log says why, and nothing of the driver's failure reaches the MCP SDK's log.
/// </summary>
public class ToolFamilyFailureTests
{
    /// <summary>Words only the driver's failure carries, which no log of the SDK's may hold.</summary>
    private const string Secret = "the driver's key is at /etc/nagwag/device.pem";

    private readonly Exception _failure = new InvalidOperationException(Secret);
    private RecordingLogs _logs = null!;
    private CameraScenario? _scenario;

    /// <summary>A fresh record of every log line.</summary>
    [SetUp]
    public void SetUp()
    {
        _logs = new RecordingLogs();
        _scenario = null;
    }

    /// <summary>The service and the logs go with the test.</summary>
    [TearDown]
    public async Task TearDown()
    {
        if (_scenario is not null)
            await _scenario.DisposeAsync();
        _logs.Dispose();
    }

    /// <summary>The camera's motor fails a pan.</summary>
    [Test]
    public async Task ACameraToolsFailure_LeavesAsTheFixedMessage()
    {
        _scenario = CameraScenario.Logged(new FailingCamera(failure: () => _failure), new PretendSpeaker(), _logs);
        await _scenario.StartInDetectionAsync();
        var arguments = new Dictionary<string, object?> { ["degrees"] = 10 };

        var result = await _scenario.Client.CallToolAsync(CameraSetPan.Wire(), arguments);

        AssertLeftAsTheFixedMessage(CameraSetPan, result);
    }

    /// <summary>The presence sensor fails a read.</summary>
    [Test]
    public async Task ASensorToolsFailure_LeavesAsTheFixedMessage()
    {
        _scenario = CameraScenario.Logged(new PretendCamera(), new PretendSpeaker(), _logs);
        await _scenario.StartInAsync(OperatingState.Watching);
        _scenario.Presence.FailWith(_failure);

        var result = await _scenario.Client.CallToolAsync(MotionGetPresence.Wire());

        AssertLeftAsTheFixedMessage(MotionGetPresence, result);
    }

    /// <summary>The speaker fails an utterance.</summary>
    [Test]
    public async Task ASpeechToolsFailure_LeavesAsTheFixedMessage()
    {
        _scenario = CameraScenario.Logged(new PretendCamera(), new FailingSpeaker(_failure), _logs);
        await _scenario.StartInAsync(OperatingState.Alert);
        var arguments = new Dictionary<string, object?> { ["text"] = "Leave the yard now." };

        var result = await _scenario.Client.CallToolAsync(AudioSpeak.Wire(), arguments);

        AssertLeftAsTheFixedMessage(AudioSpeak, result);
    }

    /// <summary>
    /// The caller read the SDK's words around the gate's fixed message, the gate logged the tool's failure cleaned,
    /// and the SDK's log holds nothing of it.
    /// </summary>
    private void AssertLeftAsTheFixedMessage(DeviceTool tool, CallToolResult result)
    {
        var expected = $"An error occurred invoking '{tool.Wire()}': {MessageText.Template(GateMessage.ToolFailed)}";
        var failed = new ToolFailedHoles(tool.Wire(), DiagnosticText.From(_failure));
        var gate = _logs.Entries.Where(line => line.Category == typeof(ToolGate).FullName).ToList();
        var sdk = _logs.Entries
            .Where(line => line.Category.StartsWith("ModelContextProtocol", StringComparison.Ordinal))
            .ToList();
        var sdkExceptions = sdk.SelectMany(line => line.Exceptions).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(expected));
            Assert.That(gate.Select(line => line.Text),
                Is.EqualTo([MessageText.Format(GateLogMessage.ToolFailed, failed)]));
            Assert.That(gate.Select(line => line.Level), Is.EqualTo([LogLevel.Warning]));
            Assert.That(sdkExceptions, Has.Some.TypeOf<ToolFailedException>());
            Assert.That(sdkExceptions, Has.None.SameAs(_failure));
            Assert.That(sdkExceptions.Select(exception => exception.ToString()), Has.None.Contain(Secret));
            Assert.That(sdk.Select(line => line.Text), Has.None.Contain(Secret));
        });
    }

    /// <summary>The one text block a result holds.</summary>
    private static string TextOf(CallToolResult result) => result.Content.OfType<TextContentBlock>().Single().Text;
}
