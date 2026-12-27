using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.Failures;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.GateLog;
using Nagwag.Devices.Service.Messages.GateLog.Holes;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Tests.Gate.Failures.PartsDown;

/// <summary>
/// A part goes down while a call runs: once the state has ended too, the caller is told to ask again only when the
/// parts its own action needs are still ok, and otherwise that the device failed, with the part's code in the log. A
/// probe tool stands behind the real gate, let in while watching and held until the test lets it go, so the order of
/// the part, the state and the failure is the test's own.
/// </summary>
public class PartDownDuringCallTests
{
    /// <summary>The tool the probe stands for, whose one need is the thermal sensor.</summary>
    private const DeviceTool Probe = DeviceTool.ThermalGetHotspots;

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private CameraStates _states = null!;
    private HealthRegister _register = null!;
    private RecordingLogs _logs = null!;
    private ILoggerFactory _factory = null!;
    private InMemoryMcp _mcp = null!;
    private Func<CancellationToken, Exception> _failure = null!;
    private TaskCompletionSource _reached = null!;
    private TaskCompletionSource _letGo = null!;

    /// <summary>
    /// The probe served behind the camera's own gate, watching, over a register whose thermal sensor and speaker have
    /// both answered ok, with every log kept.
    /// </summary>
    [SetUp]
    public async Task SetUp()
    {
        _states = new CameraStates(TimeProvider.System);
        _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);
        _logs = new RecordingLogs();
        _factory = new LoggerFactory([_logs]);
        _failure = joined => new OperationCanceledException(joined);
        _reached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _letGo = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        HealthRegister.Source thermal = new(new PretendThermalSensor(), [DevicePart.ThermalSensor]);
        HealthRegister.Source speaker = new(new PretendSpeaker(), [DevicePart.Speaker]);
        _register = new HealthRegister(DeviceProfile.Camera, [thermal, speaker], NullLogger<HealthRegister>.Instance);
        await _register.RefreshAsync(CancellationToken.None);

        var gate = new ToolGate(_states, CallPermissions.Camera, _register, _factory.CreateLogger<ToolGate>());
        var options = new McpServerToolCreateOptions { Name = Probe.Wire() };
        _mcp = await InMemoryMcp.StartAsync([McpServerTool.Create(RunProbeAsync, options)], [],
            filters: filters => filters.CallToolFilters.Add(gate.Guard));
    }

    /// <summary>A probe still held is let go; the server, the logs and the states' lease go with the test.</summary>
    [TearDown]
    public async Task TearDown()
    {
        _letGo.TrySetResult();
        await _mcp.DisposeAsync();
        _factory.Dispose();
        _logs.Dispose();
        _states.Dispose();
    }

    /// <summary>
    /// The part the call needs went down and then its state ended: however the call itself ends, the caller hears that
    /// the device failed it, never to ask again, and the gate logs the part's code once.
    /// </summary>
    [TestCaseSource(nameof(WaysToEnd))]
    public async Task ANeededPartWentDown_AndTheStateEnded_IsTheFixedFailure_LoggedByItsCode(
        Func<CancellationToken, Exception> failure, PartReason reason)
    {
        _failure = failure;
        var call = _mcp.Client.CallToolAsync(Probe.Wire()).AsTask();
        await _reached.Task.WaitAsync(Patience);

        _register.MarkDown(DevicePart.ThermalSensor, reason);
        _states.TryChange(StateInput.PresenceSensed(isNewVisit: true), out _);
        _letGo.SetResult();
        var result = await call.WaitAsync(Patience);

        AssertTheFixedFailure(result, reason);
    }

    /// <summary>
    /// A part the call doesn't need went down and then its state ended: the parts it needs are ok, so the state alone
    /// cut it off, and its caller is told to ask again.
    /// </summary>
    [Test]
    public async Task AnotherPartWentDown_AndTheStateEnded_IsAskedAgain()
    {
        var call = _mcp.Client.CallToolAsync(Probe.Wire()).AsTask();
        await _reached.Task.WaitAsync(Patience);

        _register.MarkDown(DevicePart.Speaker, PartReason.HardwareFault);
        _states.TryChange(StateInput.PresenceSensed(isNewVisit: true), out _);
        _letGo.SetResult();
        var result = await call.WaitAsync(Patience);

        var cutOff = new CallCutOffHoles(Probe.Wire(), OperatingState.Watching);
        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(MessageText.Template(GateToolMessage.StateChangedDuringCall)));
            Assert.That(GateLines(),
                Is.EqualTo([(LogLevel.Information, MessageText.Format(GateLogMessage.CallCutOff, cutOff))]));
        });
    }

    /// <summary>
    /// A call that misses its deadline while its state goes on failed because of its part, so the gate logs the part's
    /// code, never that no part was at fault.
    /// </summary>
    [Test]
    public async Task AMissedDeadline_WithTheStateStill_IsLoggedAsItsPartsCode()
    {
        _failure = _ => MissedDeadline();
        _letGo.SetResult();

        var result = await _mcp.Client.CallToolAsync(Probe.Wire()).AsTask().WaitAsync(Patience);

        AssertTheFixedFailure(result, PartReason.DriverTimedOut);
    }

    /// <summary>
    /// The three ways a call whose part went down can end, each with the code its part is down for: the part's fault, a
    /// missed deadline, and a bare cancellation that names no part.
    /// </summary>
    private static IEnumerable<TestCaseData> WaysToEnd()
    {
        yield return Ending("a part's fault", PartReason.HardwareFault,
            _ => new PartFailedException(DevicePart.ThermalSensor, PartReason.HardwareFault));
        yield return Ending("a missed deadline", PartReason.DriverTimedOut, _ => MissedDeadline());
        yield return Ending("a bare cancellation", PartReason.NoResponse,
            joined => new OperationCanceledException(joined));
    }

    /// <summary>One way to end, shown under this name.</summary>
    private static TestCaseData Ending(string name, PartReason reason, Func<CancellationToken, Exception> failure) =>
        new TestCaseData(failure, reason).SetArgDisplayNames(name);

    /// <summary>The thermal sensor's driver didn't answer in time.</summary>
    private static DriverTimedOutException MissedDeadline() =>
        new([DevicePart.ThermalSensor], TimeSpan.FromSeconds(1));

    /// <summary>
    /// The caller read the gate's one fixed failure, and the gate wrote one line, a warning with the part's code.
    /// </summary>
    private void AssertTheFixedFailure(CallToolResult result, PartReason reason)
    {
        var partFailed = new ToolPartFailedHoles(Probe.Wire(), reason.Wire());
        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(FixedFailure.TextFor(Probe)));
            Assert.That(GateLines(),
                Is.EqualTo([(LogLevel.Warning, MessageText.Format(GateLogMessage.ToolPartFailed, partFailed))]));
        });
    }

    /// <summary>The lines the gate itself logged, each its level and its words.</summary>
    private List<(LogLevel Level, string Text)> GateLines() =>
    [
        .. _logs.Entries.Where(line => line.Category == typeof(ToolGate).FullName)
            .Select(line => (line.Level, line.Text))
    ];

    /// <summary>
    /// Begins as every tool does, waits for the test to let it go, and fails as the test says, on its call's token
    /// joined with its state's lease.
    /// </summary>
    private async Task<string> RunProbeAsync(
        RequestContext<CallToolRequestParams> call, CancellationToken cancellationToken)
    {
        var ticket = AdmittedCall.TicketFor(call, Probe);
        using var joined = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, ticket.Lease);
        _reached.TrySetResult();
        await _letGo.Task;
        throw _failure(joined.Token);
    }

    /// <summary>The one text block a result holds.</summary>
    private static string TextOf(CallToolResult result) => result.Content.OfType<TextContentBlock>().Single().Text;
}
