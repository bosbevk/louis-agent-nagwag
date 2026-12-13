using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Lights;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.Gate.Holes;
using Nagwag.Devices.Service.Messages.Gate.Holes.Arguments;
using Nagwag.Devices.Service.Messages.GateLog;
using Nagwag.Devices.Service.Messages.GateLog.Holes;
using Nagwag.Devices.Service.Messages.Lights;
using Nagwag.Devices.Service.Messages.Lights.Holes;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Hosting;
using Nagwag.Devices.Service.Tests.Lights;
using static Nagwag.Devices.Contract.State.OperatingState;

namespace Nagwag.Devices.Service.Tests.Tools;

/// <summary>
/// The lights' tool behind the camera's gate, over the pretend lights' real driver: "on" and "off" reach it, any other
/// argument is refused before the SDK reads it or the driver is asked, an argument that isn't what the gate let in
/// never reaches the driver, and a refused call leaves the lights and their health as they were. Its schema and hints
/// are pinned, and each switch that succeeds writes its one line.
/// </summary>
public sealed class LightsToolsTests
{
    private static readonly string Tool = DeviceTool.InfraredSetIllumination.Wire();

    private LightsRig _rig = null!;

    /// <summary>The lights' tool behind the real gate, its lights qualified and ok, the camera in Boot.</summary>
    [SetUp]
    public async Task SetUp() => _rig = await LightsRig.StartAsync();

    /// <summary>The rig goes with the test.</summary>
    [TearDown]
    public async Task TearDown() => await _rig.DisposeAsync();

    /// <summary>In Verification, "on" lights the lights and "off" darkens them, each answered in words.</summary>
    [Test]
    public async Task OnAndOff_ReachTheTool()
    {
        _rig.WalkTo(Verification);

        var on = await _rig.CallAsync(LightsOutput.On);
        var litByOn = _rig.Hardware.IsLit;
        var off = await _rig.CallAsync(LightsOutput.Off);

        Assert.Multiple(() =>
        {
            Assert.That(on.IsError, Is.Not.True, LightsRig.TextOf(on));
            Assert.That(LightsRig.TextOf(on), Is.EqualTo(Set(LightsOutput.On)));
            Assert.That(litByOn, Is.True);
            Assert.That(LightsRig.TextOf(off), Is.EqualTo(Set(LightsOutput.Off)));
            Assert.That(_rig.Hardware.IsLit, Is.False);
        });
    }

    /// <summary>
    /// In Verification, where an on is allowed, any argument that isn't exactly "on" or "off" in lower case is refused
    /// by the gate, naming the tool: neither the SDK's reading of the arguments nor the driver is reached, nothing is
    /// lit, the lights' health stays ok, and neither the gate nor the turn writes a line.
    /// </summary>
    [TestCase("""{"output":"On"}""")]
    [TestCase("""{"output":"ON"}""")]
    [TestCase("""{"output":" on "}""")]
    [TestCase("""{"output":"off,on"}""")]
    [TestCase("""{"output":"1"}""")]
    [TestCase("""{"output":1}""")]
    [TestCase("""{"output":0}""")]
    [TestCase("""{"output":true}""")]
    [TestCase("""{"output":null}""")]
    [TestCase("""{"output":[]}""")]
    [TestCase("""{"output":{}}""")]
    [TestCase("{}")]
    [TestCase("""{"output":"off","Output":"on"}""")]
    public async Task AnArgumentNotExactlyOnOrOff_IsRefused_BeforeTheBinderOrTheDriver(string arguments)
    {
        _rig.WalkTo(Verification);
        var refused = new ArgumentRefusedHoles(Tool);

        var result = await _rig.CallAsync(arguments);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(LightsRig.TextOf(result),
                Is.EqualTo(MessageText.Format(GateToolMessage.ArgumentRefused, refused)));
            Assert.That(_rig.Hardware.IsLit, Is.False);
            Assert.That(_rig.LightsHealth, Is.EqualTo(PartHealth.Ok(DevicePart.InfraredLights)));
            Assert.That(_rig.LinesOf<ToolGate>(), Is.Empty);
            Assert.That(_rig.LinesOf<LightsTurn>(), Is.Empty);
        });
    }

    /// <summary>
    /// An on refused by the state, in Watching, leaves the lights dark and their health ok, and the turn writes
    /// nothing.
    /// </summary>
    [Test]
    public async Task AnOnRefusedForTheState_ChangesNeitherTheLightsNorTheirHealth()
    {
        _rig.WalkTo(Watching);
        var notNow = new StateRefusedHoles(Tool, Watching);

        var result = await _rig.CallAsync(LightsOutput.On);

        Assert.Multiple(() =>
        {
            Assert.That(LightsRig.TextOf(result), Is.EqualTo(MessageText.Format(GateToolMessage.StateRefused, notNow)));
            Assert.That(_rig.LightsHealth, Is.EqualTo(PartHealth.Ok(DevicePart.InfraredLights)));
            Assert.That(_rig.Hardware.IsLit, Is.False);
            Assert.That(_rig.LinesOf<LightsTurn>(), Is.Empty);
        });
    }

    /// <summary>
    /// In Verification with the lights marked down, an on is refused, naming the lights; they stay dark, their health
    /// stays as it was marked, and the turn writes nothing.
    /// </summary>
    [Test]
    public async Task AnOnRefusedForTheLightsHealth_ChangesNeitherTheLightsNorTheirHealth()
    {
        _rig.WalkTo(Verification);
        _rig.Register.MarkDown(DevicePart.InfraredLights, PartReason.Overheated);
        var marked = _rig.LightsHealth;
        var part = new PartNotOkHoles("infrared_lights", "unavailable", "overheated");
        var notOk = new PartsNotOkHoles(Tool, MessageText.Format(GateToolMessage.PartNotOk, part));

        var result = await _rig.CallAsync(LightsOutput.On);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(LightsRig.TextOf(result), Is.EqualTo(MessageText.Format(GateToolMessage.PartsNotOk, notOk)));
            Assert.That(_rig.LightsHealth, Is.EqualTo(marked));
            Assert.That(_rig.Hardware.IsLit, Is.False);
            Assert.That(_rig.LinesOf<LightsTurn>(), Is.Empty);
        });
    }

    /// <summary>
    /// Once a pass reads the lights with no current, the register sees them unavailable for bad readings, and an on in
    /// Verification is refused naming that reason; they stay dark and the turn writes nothing.
    /// </summary>
    [Test]
    public async Task AnOnWithTheCurrentUnmeasured_IsRefusedForBadReadings()
    {
        _rig.WalkTo(Verification);
        _rig.Hardware.StopMeasuringCurrent();
        _rig.Clock.Advance(_rig.Hardware.Limits.SamplingPeriod);
        await ControllerRig.UntilAsync(() => !_rig.Driver.ReadLatest().Reading.CurrentAmps.IsMeasured,
            "The loop's pass with no current");
        await _rig.Register.RefreshAsync(CancellationToken.None);
        var part = new PartNotOkHoles("infrared_lights", "unavailable", "bad_readings");
        var notOk = new PartsNotOkHoles(Tool, MessageText.Format(GateToolMessage.PartNotOk, part));

        var result = await _rig.CallAsync(LightsOutput.On);

        Assert.Multiple(() =>
        {
            Assert.That(_rig.LightsHealth,
                Is.EqualTo(new PartHealth(DevicePart.InfraredLights, PartCondition.Unavailable,
                    PartReason.BadReadings)));
            Assert.That(result.IsError, Is.True);
            Assert.That(LightsRig.TextOf(result), Is.EqualTo(MessageText.Format(GateToolMessage.PartsNotOk, notOk)));
            Assert.That(_rig.Hardware.IsLit, Is.False);
            Assert.That(_rig.LinesOf<LightsTurn>(), Is.Empty);
        });
    }

    /// <summary>The listed schema takes one argument, output, a string that is "off" or "on".</summary>
    [Test]
    public async Task TheListedSchema_TakesOutput_AsOffOrOn()
    {
        var tools = await _rig.Client.ListToolsAsync();

        var output = tools.Single().JsonSchema.GetProperty("properties").GetProperty("output");
        Assert.Multiple(() =>
        {
            Assert.That(output.GetProperty("type").GetString(), Is.EqualTo("string"));
            Assert.That(output.GetProperty("enum").EnumerateArray().Select(name => name.GetString()),
                Is.EqualTo(new[] { "off", "on" }));
        });
    }

    /// <summary>
    /// The tool's title is pinned too. It says it changes the world outside, destroys nothing, and leaves the lights as
    /// once did when asked twice.
    /// </summary>
    [Test]
    public async Task TheTitleAndFourHints_ArePinned()
    {
        var tools = await _rig.Client.ListToolsAsync();

        var hints = tools.Single().ProtocolTool.Annotations;
        Assert.Multiple(() =>
        {
            Assert.That(tools.Single().Name, Is.EqualTo(Tool));
            Assert.That(tools.Single().ProtocolTool.Title, Is.EqualTo("infrared.set_illumination"));
            Assert.That(hints?.ReadOnlyHint, Is.False);
            Assert.That(hints?.DestructiveHint, Is.False);
            Assert.That(hints?.IdempotentHint, Is.True);
            Assert.That(hints?.OpenWorldHint, Is.True);
        });
    }

    /// <summary>Each switch that succeeds writes one line, naming who asked and the output.</summary>
    [Test]
    public async Task EachSuccessfulSwitch_WritesItsOneLine()
    {
        _rig.WalkTo(Verification);

        await _rig.CallAsync(LightsOutput.On);
        await _rig.CallAsync(LightsOutput.Off);

        Assert.That(_rig.LinesOf<LightsTurn>(),
            Is.EqualTo(new[]
            {
                LightsRig.SwitchLine(LogLevel.Information, LightsOutput.On),
                LightsRig.SwitchLine(LogLevel.Information, LightsOutput.Off)
            }));
    }

    /// <summary>
    /// A switch refused, an on in Watching, or failed, an off whose output can't be read back, writes no line.
    /// </summary>
    [Test]
    public async Task ARefusedOrFailedSwitch_WritesNone()
    {
        _rig.WalkTo(Watching);

        var refused = await _rig.CallAsync(LightsOutput.On);
        _rig.Hardware.Fail(LightsCall.ReadOutput);
        var failed = await _rig.CallAsync(LightsOutput.Off);

        Assert.Multiple(() =>
        {
            Assert.That(refused.IsError, Is.True);
            Assert.That(failed.IsError, Is.True);
            Assert.That(LightsRig.TextOf(failed), Does.EndWith(MessageText.Template(GateToolMessage.ToolFailed)));
            Assert.That(_rig.LinesOf<LightsTurn>(), Is.Empty);
        });
    }

    /// <summary>
    /// An argument that isn't the action its call was let in for is the device's own defect: the driver is never
    /// asked, the caller reads the gate's one fixed failure, and the gate logs once, as a warning, which output and
    /// which action: "on" let in as the off, and "off" let in as the on.
    /// </summary>
    [TestCase(LightsOutput.On, DeviceAction.InfraredLightsOff, "infrared_lights_off")]
    [TestCase(LightsOutput.Off, DeviceAction.InfraredLightsOn, "infrared_lights_on")]
    public async Task AnArgumentThatIsNotTheAdmittedAction_NeverReachesTheDriver(
        LightsOutput output,
        DeviceAction admitted,
        string admittedText)
    {
        // Behind the real gate, which lets the call in for its own output, a filter gives it the other action.
        await using var rig = await LightsRig.StartAsync(next => (call, token) =>
        {
            AdmittedCall.Admit(call, AdmittedCall.TicketOf(call)!, admitted);
            return next(call, token);
        });
        rig.WalkTo(Verification);

        var result = await rig.CallAsync(output);

        var mismatch = new NotTheAdmittedActionHoles(output.Wire(), admittedText);
        var defect = new InvalidOperationException(MessageText.Format(LightsMessage.NotTheAdmittedAction, mismatch));
        var failed = new ToolFailedHoles(Tool, DiagnosticText.From(defect));
        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(LightsRig.TextOf(result), Does.EndWith(MessageText.Template(GateToolMessage.ToolFailed)));
            Assert.That(rig.LinesOf<ToolGate>(),
                Is.EqualTo(new[] { (LogLevel.Warning, MessageText.Format(GateLogMessage.ToolFailed, failed)) }));
            Assert.That(rig.Hardware.IsLit, Is.False);
            Assert.That(rig.LinesOf<LightsTurn>(), Is.Empty);
        });
    }

    /// <summary>
    /// A call that comes with no action from the gate is the device's own defect: the driver is never asked, the
    /// caller reads the gate's one fixed failure, and the gate logs once, as a warning, which output came with no
    /// action.
    /// </summary>
    [Test]
    public async Task AnAdmittedCallWithNoAction_NeverReachesTheDriver()
    {
        // Behind the real gate, which lets the call in, a filter takes the action out and leaves the rest.
        await using var rig = await LightsRig.StartAsync(next => (call, token) =>
        {
            var key = call.Items.Single(item => item.Value is DeviceAction).Key;
            call.Items.Remove(key);
            return next(call, token);
        });
        rig.WalkTo(Verification);

        var result = await rig.CallAsync(LightsOutput.On);

        var missing = new NoAdmittedActionHoles(LightsOutput.On.Wire());
        var defect = new InvalidOperationException(MessageText.Format(LightsMessage.NoAdmittedAction, missing));
        var failed = new ToolFailedHoles(Tool, DiagnosticText.From(defect));
        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(LightsRig.TextOf(result), Does.EndWith(MessageText.Template(GateToolMessage.ToolFailed)));
            Assert.That(rig.LinesOf<ToolGate>(),
                Is.EqualTo(new[] { (LogLevel.Warning, MessageText.Format(GateLogMessage.ToolFailed, failed)) }));
            Assert.That(rig.Hardware.IsLit, Is.False);
            Assert.That(rig.LinesOf<LightsTurn>(), Is.Empty);
        });
    }

    /// <summary>
    /// An on in Verification that reaches its tool with no ticket from the gate is the device's own defect: the caller
    /// reads the gate's one fixed failure, the gate logs once, as a warning, that the tool had no ticket, and the
    /// driver is never asked, so the lights stay dark and the turn writes nothing.
    /// </summary>
    [Test]
    public async Task AnOnWithNoTicket_IsTheDevicesDefect_AndNeverReachesTheDriver()
    {
        // Behind the real gate, which lets the call in, a filter takes away all the gate gave it.
        await using var rig = await LightsRig.StartAsync(next => (call, token) =>
        {
            call.Items.Clear();
            return next(call, token);
        });
        rig.WalkTo(Verification);

        var result = await rig.CallAsync(LightsOutput.On);

        var noTicket = new NoTicketHoles(Tool);
        var defect = new InvalidOperationException(MessageText.Format(GateLogMessage.NoTicket, noTicket));
        var failed = new ToolFailedHoles(Tool, DiagnosticText.From(defect));
        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(LightsRig.TextOf(result), Does.EndWith(MessageText.Template(GateToolMessage.ToolFailed)));
            Assert.That(rig.LinesOf<ToolGate>(),
                Is.EqualTo(new[] { (LogLevel.Warning, MessageText.Format(GateLogMessage.ToolFailed, failed)) }));
            Assert.That(rig.Hardware.IsLit, Is.False);
            Assert.That(rig.LinesOf<LightsTurn>(), Is.Empty);
        });
    }

    /// <summary>
    /// On a camera with no lights fitted, an off is let in by the gate, as always, but no tool answers it, so it is
    /// never answered as a success.
    /// </summary>
    [Test]
    public async Task WithNoLightsFitted_AnOff_IsNeverAnsweredAsASuccess()
    {
        await using var device = await InMemoryDeviceService.StartAsync(new PretendCamera());
        var off = new Dictionary<string, object?> { ["output"] = LightsOutput.Off.Wire() };

        CallToolResult? result = null;
        try
        {
            result = await device.Client.CallToolAsync(Tool, off).AsTask().WaitAsync(LightsRig.Patience);
        }
        // An error the SDK raises for a tool it doesn't serve is no success either.
        catch (McpException)
        {
        }

        Assert.That(result is { IsError: not true }, Is.False);
    }

    /// <summary>What the tool answers once the lights are switched to this output.</summary>
    private static string Set(LightsOutput output)
    {
        var set = new IlluminationSetHoles(output.Wire());
        return MessageText.Format(LightsToolMessage.IlluminationSet, set);
    }
}
