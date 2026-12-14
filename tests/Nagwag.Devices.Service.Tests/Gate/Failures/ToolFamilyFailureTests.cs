using System.Text.Json;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Gate.Failures;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.Gate.Holes;
using Nagwag.Devices.Service.Messages.Gate.Holes.Arguments;
using Nagwag.Devices.Service.Messages.GateLog;
using Nagwag.Devices.Service.Messages.GateLog.Holes;
using Nagwag.Devices.Service.Tests.State;
using Nagwag.Devices.Service.Tests.Tools.Fakes;
using static Nagwag.Devices.Contract.Tools.DeviceTool;

namespace Nagwag.Devices.Service.Tests.Gate.Failures;

/// <summary>
/// All six tools, served whole, each failing in its driver once it began: each caller reads the one fixed message,
/// the device's own log says why, and nothing of the driver's failure reaches the MCP SDK's log. An angle the SDK
/// can't read never begins the pan, and its caller is asked to check its arguments.
/// </summary>
public class ToolFamilyFailureTests
{
    /// <summary>
    /// Words only the driver's failure, or the caller's angle, carries, which no log of the SDK's may hold.
    /// </summary>
    private const string Secret = "the driver's key is at /etc/nagwag/device.pem";

    /// <summary>An angle that is a word, the secret's words, as the caller sends it.</summary>
    private const string SecretAngle = $"\"{Secret}\"";

    private Exception _failure = null!;
    private RecordingLogs _logs = null!;
    private CameraScenario? _scenario;

    /// <summary>A fresh record of every log line, and a driver's failure that holds the secret.</summary>
    [SetUp]
    public void SetUp()
    {
        _failure = new InvalidOperationException(Secret);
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

    /// <summary>The camera's motor fails a pan, and a tilt.</summary>
    [TestCase(CameraSetPan)]
    [TestCase(CameraSetTilt)]
    public async Task ACameraMovesFailure_LeavesAsTheFixedMessage(DeviceTool move)
    {
        _scenario = CameraScenario.Logged(new FailingCamera(failure: () => _failure), new PretendSpeaker(), _logs);
        await _scenario.StartInDetectionAsync();
        var arguments = new Dictionary<string, object?> { ["degrees"] = 10 };

        var result = await _scenario.Client.CallToolAsync(move.Wire(), arguments);

        AssertLeftAsTheFixedMessage(move, result, ToolFailedLine(move));
    }

    /// <summary>The camera fails a picture.</summary>
    [Test]
    public async Task ACameraPicturesFailure_LeavesAsTheFixedMessage()
    {
        _failure = new NotSupportedException();
        _scenario = CameraScenario.Logged(new FailingCamera(), new PretendSpeaker(), _logs);
        await _scenario.StartInDetectionAsync();

        var result = await _scenario.Client.CallToolAsync(CameraCaptureFrame.Wire());

        AssertLeftAsTheFixedMessage(CameraCaptureFrame, result, ToolFailedLine(CameraCaptureFrame));
    }

    /// <summary>The presence sensor fails a read.</summary>
    [Test]
    public async Task ASensorToolsFailure_LeavesAsTheFixedMessage()
    {
        _scenario = CameraScenario.Logged(new PretendCamera(), new PretendSpeaker(), _logs);
        await _scenario.StartInAsync(OperatingState.Watching);
        _scenario.Presence.FailWith(_failure);

        var result = await _scenario.Client.CallToolAsync(MotionGetPresence.Wire());

        AssertLeftAsTheFixedMessage(MotionGetPresence, result, ToolFailedLine(MotionGetPresence));
    }

    /// <summary>
    /// The radar driver makes a reading that can't be, which throws an argument exception inside the tool: that is the
    /// device's failure, never the caller's arguments, whatever the exception's type.
    /// </summary>
    [Test]
    public async Task ABrokenRadarReading_IsTheDevicesFailure()
    {
        _failure = Assert.Throws<ArgumentOutOfRangeException>(() => _ = new RadarReading(true, double.NaN));
        _scenario = CameraScenario.Logged(new PretendCamera(), new PretendSpeaker(), _logs);
        await _scenario.StartInAsync(OperatingState.Watching);
        _scenario.Presence.FailWith(_failure);

        var result = await _scenario.Client.CallToolAsync(MotionGetPresence.Wire());

        AssertLeftAsTheFixedMessage(MotionGetPresence, result, ToolFailedLine(MotionGetPresence));
    }

    /// <summary>
    /// The thermal sensor fails a search with its part's fault, which the gate logs as the part's code.
    /// </summary>
    [Test]
    public async Task AThermalToolsFailure_LeavesAsTheFixedMessage()
    {
        _scenario = CameraScenario.Logged(new PretendCamera(), new PretendSpeaker(), _logs);
        await _scenario.StartInAsync(OperatingState.Watching);
        var fault = new PartHealth(DevicePart.ThermalSensor, PartCondition.Unavailable, PartReason.HardwareFault);
        _scenario.Thermal.Answer(fault);

        var result = await _scenario.Client.CallToolAsync(ThermalGetHotspots.Wire());

        var partFailed = new ToolPartFailedHoles(ThermalGetHotspots.Wire(), PartReason.HardwareFault.Wire());
        AssertLeftAsTheFixedMessage(ThermalGetHotspots, result,
            MessageText.Format(GateLogMessage.ToolPartFailed, partFailed));
    }

    /// <summary>
    /// An angle the SDK can't read as a whole number, or none at all, never reaches the camera: its caller is asked to
    /// check its arguments, the gate logs it once at Information, and the SDK logs no error and nothing it held.
    /// </summary>
    [TestCase("1.5")]
    [TestCase("1e400")]
    [TestCase("\"NaN\"")]
    [TestCase("null")]
    [TestCase(SecretAngle)]
    [TestCase(null)]
    public async Task AnAngleThatCantBeRead_AsksTheCallerToCheckItsArguments(string? degrees)
    {
        var camera = new FailingCamera();
        _scenario = CameraScenario.Logged(camera, new PretendSpeaker(), _logs);
        await _scenario.StartInDetectionAsync();
        var arguments = new Dictionary<string, object?>();
        if (degrees is not null)
            arguments["degrees"] = JsonElement.Parse(degrees);

        var result = await _scenario.Client.CallToolAsync(CameraSetPan.Wire(), arguments);

        var unreadable = new ArgumentsUnreadableHoles(CameraSetPan.Wire());
        var notRead = new ArgumentsNotReadHoles(CameraSetPan.Wire(), string.Empty);
        var gate = GateLines();
        var sdk = SdkLines();
        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result),
                Is.EqualTo(MessageText.Format(GateToolMessage.ArgumentsUnreadable, unreadable)));
            Assert.That(camera.Asked, Is.Zero);
            Assert.That(gate, Has.Count.EqualTo(1));
            Assert.That(gate.Select(line => line.Level), Is.EqualTo([LogLevel.Information]));
            Assert.That(gate.Select(line => line.Text),
                Has.All.StartWith(MessageText.Format(GateLogMessage.ArgumentsNotRead, notRead)));
            Assert.That(gate.Select(line => line.Exception), Has.All.Null);
            Assert.That(sdk.Select(line => line.Level), Has.None.GreaterThanOrEqualTo(LogLevel.Error));
            Assert.That(sdk.SelectMany(line => line.Exceptions).Select(exception => exception.ToString()),
                Has.None.Contain(Secret));
            Assert.That(sdk.Select(line => line.Text), Has.None.Contain(Secret));
        });
    }

    /// <summary>The speaker fails an utterance.</summary>
    [Test]
    public async Task ASpeechToolsFailure_LeavesAsTheFixedMessage()
    {
        _scenario = CameraScenario.Logged(new PretendCamera(), new FailingSpeaker(_failure), _logs);
        await _scenario.StartInAsync(OperatingState.Alert);
        var arguments = new Dictionary<string, object?> { ["text"] = "Leave the yard now." };

        var result = await _scenario.Client.CallToolAsync(AudioSpeak.Wire(), arguments);

        AssertLeftAsTheFixedMessage(AudioSpeak, result, ToolFailedLine(AudioSpeak));
    }

    /// <summary>The line the gate logs for this tool's failure with no part at fault, cleaned.</summary>
    private string ToolFailedLine(DeviceTool tool)
    {
        var failed = new ToolFailedHoles(tool.Wire(), DiagnosticText.From(_failure));
        return MessageText.Format(GateLogMessage.ToolFailed, failed);
    }

    /// <summary>
    /// The caller read the SDK's words around the gate's fixed message, the gate logged the tool's failure as this
    /// line, at Warning, and the SDK's log holds nothing of it.
    /// </summary>
    private void AssertLeftAsTheFixedMessage(DeviceTool tool, CallToolResult result, string gateLine)
    {
        var fixedText = MessageText.Template(GateToolMessage.ToolFailed);
        var expected = $"An error occurred invoking '{tool.Wire()}': {fixedText}";
        var gate = GateLines();
        var sdk = SdkLines();
        var sdkExceptions = sdk.SelectMany(line => line.Exceptions).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(expected));
            Assert.That(gate.Select(line => line.Text), Is.EqualTo([gateLine]));
            Assert.That(gate.Select(line => line.Level), Is.EqualTo([LogLevel.Warning]));
            Assert.That(sdkExceptions, Has.Some.TypeOf<ToolFailedException>());
            Assert.That(sdkExceptions, Has.None.SameAs(_failure));
            Assert.That(sdkExceptions.Select(exception => exception.ToString()), Has.None.Contain(Secret));
            Assert.That(sdk.Select(line => line.Text), Has.None.Contain(Secret));
        });
    }

    /// <summary>The lines the gate itself logged.</summary>
    private List<LogEntry> GateLines() =>
        [.. _logs.Entries.Where(line => line.Category == typeof(ToolGate).FullName)];

    /// <summary>The lines the MCP SDK logged.</summary>
    private List<LogEntry> SdkLines() =>
        [.. _logs.Entries.Where(line => line.Category.StartsWith("ModelContextProtocol", StringComparison.Ordinal))];

    /// <summary>The one text block a result holds.</summary>
    private static string TextOf(CallToolResult result) => result.Content.OfType<TextContentBlock>().Single().Text;
}
