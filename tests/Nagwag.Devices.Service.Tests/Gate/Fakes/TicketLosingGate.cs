using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.GateLog;
using Nagwag.Devices.Service.Messages.GateLog.Holes;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Gate.Failures;

namespace Nagwag.Devices.Service.Tests.Gate.Fakes;

/// <summary>
/// The camera's real gate, letting every call in, and after it a filter that takes the call's ticket and action away
/// before its tool runs, as a defect of the device's own would. Every line the gate writes is kept.
/// </summary>
internal sealed class TicketLosingGate : IDisposable
{
    private readonly RecordingLogs _logs = new();
    private readonly LoggerFactory _factory;
    private readonly CameraStates _states = new(TimeProvider.System);
    private readonly ToolGate _gate;

    /// <summary>A gate whose table allows every action in any state, so only the lost ticket can stop a call.</summary>
    public TicketLosingGate()
    {
        _factory = new LoggerFactory([_logs]);
        var everyAction = Enum.GetValues<DeviceAction>().ToHashSet();
        var permissions = new CallPermissions(everyAction, everyAction);
        var register = new HealthRegister(DeviceProfile.Camera, [], NullLogger<HealthRegister>.Instance);
        _gate = new ToolGate(_states, permissions, register, _factory.CreateLogger<ToolGate>());
    }

    /// <summary>The filters to serve the tools behind: the gate first, outermost, then the ticket's loss.</summary>
    public Action<McpRequestFilters> Filters => filters =>
    {
        filters.CallToolFilters.Add(_gate.Guard);
        filters.CallToolFilters.Add(next => (call, token) =>
        {
            call.Items.Clear();
            return next(call, token);
        });
    };

    /// <summary>
    /// The tool failed as the device's own defect: the caller read the gate's one fixed failure, and the gate wrote
    /// one warning that the tool was reached with no ticket.
    /// </summary>
    public void AssertFailedWithNoTicket(DeviceTool tool, CallToolResult result)
    {
        var noTicket = new NoTicketHoles(tool.Wire());
        var defect = new InvalidOperationException(MessageText.Format(GateLogMessage.NoTicket, noTicket));
        var failed = new ToolFailedHoles(tool.Wire(), DiagnosticText.From(defect));
        var line = (LogLevel.Warning, MessageText.Format(GateLogMessage.ToolFailed, failed));
        var text = string.Concat(result.Content.OfType<TextContentBlock>().Select(block => block.Text));
        var gateLines = _logs.Entries
            .Where(entry => entry.Category == typeof(ToolGate).FullName)
            .Select(entry => (entry.Level, entry.Text));
        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(text, Does.EndWith(MessageText.Template(GateToolMessage.ToolFailed)));
            Assert.That(gateLines, Is.EqualTo(new[] { line }));
        });
    }

    /// <summary>The state's lease and the logs go with the gate.</summary>
    public void Dispose()
    {
        _states.Dispose();
        _factory.Dispose();
        _logs.Dispose();
    }
}
