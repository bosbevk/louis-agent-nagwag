using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.Gate.Holes;
using Nagwag.Devices.Service.Messages.GateLog;
using Nagwag.Devices.Service.Messages.GateLog.Holes;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Gate.Fakes;
using Nagwag.Devices.Service.Tests.Health.Fakes;

namespace Nagwag.Devices.Service.Tests.Gate;

/// <summary>
/// A tool whose action is on the always-allowed list passes the gate whatever the camera's state and whatever its
/// parts, as an off must; the same tool off the list is held to both, and a name only like it gets nothing. The gate
/// stands in front of a probe tool of that name, in Boot, with the thermal sensor not checked yet.
/// </summary>
public class AlwaysAllowedTests
{
    private const DeviceTool Probe = DeviceTool.ThermalGetHotspots;

    /// <summary>The one action the probe's tool asks for.</summary>
    private const DeviceAction ProbeAction = DeviceAction.ThermalGetHotspots;

    /// <summary>Every action bound to its state's lease, so a change of state cuts off any call of them.</summary>
    private static readonly IReadOnlySet<DeviceAction> EveryAction = Enum.GetValues<DeviceAction>().ToHashSet();

    private CameraStates _states = null!;
    private HealthRegister _register = null!;
    private RecordingLogger<ToolGate> _log = null!;
    private bool _reached;

    /// <summary>A camera in Boot, its thermal sensor given and not checked yet, and the gate's log kept.</summary>
    [SetUp]
    public void SetUp()
    {
        _states = new CameraStates(TimeProvider.System);
        HealthRegister.Source thermal = new(new PretendThermalSensor(), [DevicePart.ThermalSensor]);
        _register = new HealthRegister(DeviceProfile.Camera, [thermal], NullLogger<HealthRegister>.Instance);
        _log = new RecordingLogger<ToolGate>();
        _reached = false;
    }

    /// <summary>The states' lease goes with the test.</summary>
    [TearDown]
    public void TearDown() => _states.Dispose();

    /// <summary>On the list, the tool is let in, though Boot allows nothing and its part isn't ok.</summary>
    [Test]
    public async Task AToolAlwaysAllowed_IsLetIn_WhateverTheStateAndItsParts()
    {
        var permissions = new CallPermissions(new HashSet<DeviceAction> { ProbeAction }, EveryAction);
        await using var mcp = await ServedAsync(permissions);

        var result = await mcp.Client.CallToolAsync(Probe.Wire());

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.Not.True);
            Assert.That(_reached, Is.True);
        });
    }

    /// <summary>Off the list, the same tool in the same camera is refused, and never reached.</summary>
    [Test]
    public async Task TheSameToolOffTheList_IsRefused()
    {
        await using var mcp = await ServedAsync(CallPermissions.Camera);

        var result = await mcp.Client.CallToolAsync(Probe.Wire());

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(_reached, Is.False);
        });
    }

    /// <summary>
    /// A name only like the tool's, in another case, as its member's name or with spaces around it, gets none of its
    /// permission: the gate refuses it as no tool, though the tool itself is always allowed, and nothing is reached.
    /// Over this transport no header stands in front, so the gate is the first to read the name.
    /// </summary>
    [TestCase("ThermalGetHotspots")]
    [TestCase("THERMAL_GET_HOTSPOTS")]
    [TestCase(" thermal_get_hotspots ")]
    public async Task ANameOnlyLikeTheTools_IsRefusedAsNoTool(string name)
    {
        var permissions = new CallPermissions(new HashSet<DeviceAction> { ProbeAction }, EveryAction);
        await using var mcp = await ServedAsync(permissions);
        var notATool = new NotAToolHoles(name);

        var result = await mcp.Client.CallToolAsync(name);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(MessageText.Format(GateToolMessage.NotATool, notATool)));
            Assert.That(_reached, Is.False);
        });
    }

    /// <summary>
    /// A list that fails while the gate asks it fails the gate's deciding, and the call is answered with the gate's one
    /// fixed failure, never the SDK's words or the failure's own; the failure is logged, cleaned, and nothing is
    /// reached.
    /// </summary>
    [Test]
    public async Task AFailureWhileDeciding_IsAnsweredWithTheGatesFixedFailure()
    {
        var broken = new InvalidOperationException("lost /dev/i2c-1\r\nfail: forged line");
        var brokenPermissions = new CallPermissions(new BrokenActionList(broken), EveryAction);
        await using var mcp = await ServedAsync(brokenPermissions);

        var result = await mcp.Client.CallToolAsync(Probe.Wire());

        var fixedText = MessageText.Template(GateToolMessage.ToolFailed);
        var expected = $"An error occurred invoking '{Probe.Wire()}': {fixedText}";
        var failed = new AdmissionFailedHoles(Probe.Wire(), DiagnosticText.From(broken));
        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(expected));
            Assert.That(_reached, Is.False);
            Assert.That(_log.Lines,
                Is.EqualTo(new[] { (LogLevel.Warning, MessageText.Format(GateLogMessage.AdmissionFailed, failed)) }));
        });
    }

    /// <summary>The words of a result, all in one.</summary>
    private static string TextOf(CallToolResult result) =>
        string.Concat(result.Content.OfType<TextContentBlock>().Select(block => block.Text));

    /// <summary>The probe served behind a gate with these permissions.</summary>
    private Task<InMemoryMcp> ServedAsync(CallPermissions permissions)
    {
        var gate = new ToolGate(_states, permissions, _register, _log);
        return InMemoryMcp.StartAsync([ProbeTool()], [], filters: filters => filters.CallToolFilters.Add(gate.Guard));
    }

    /// <summary>A tool with the probe's name that notes it ran.</summary>
    private McpServerTool ProbeTool()
    {
        var options = new McpServerToolCreateOptions { Name = Probe.Wire() };
        return McpServerTool.Create(
            (RequestContext<CallToolRequestParams> _) =>
            {
                _reached = true;
                return "ran";
            },
            options);
    }
}
