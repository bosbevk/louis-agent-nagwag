using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Gate.Failures;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.GateLog;
using Nagwag.Devices.Service.Messages.GateLog.Holes;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Tests.Gate.Failures;

/// <summary>
/// A call of an action never bound to its state's lease, as the lights' off is, that fails after its state changed:
/// the caller hears that it failed, never "ask again", since the change didn't cut it off; and the caller's own
/// cancellation still comes back as theirs. A probe whose action stands in for a never-stale one is let in by a real
/// gate, in Boot, and a filter outside the gate sees exactly what the gate gives back.
/// </summary>
public class NeverStaleFailureTests
{
    private const DeviceTool Probe = DeviceTool.ThermalGetHotspots;

    /// <summary>The probe's action, standing in for one never bound to its state's lease.</summary>
    private const DeviceAction NeverStale = DeviceAction.ThermalGetHotspots;

    /// <summary>Words only the tool's own failure carries.</summary>
    private const string Secret = "the driver's key is at /etc/nagwag/device.pem";

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private CameraStates _states = null!;
    private RecordingLogs _logs = null!;
    private ILoggerFactory _factory = null!;
    private InMemoryMcp _mcp = null!;
    private Func<CancellationToken, Exception> _failure = null!;
    private Exception? _toolThrew;
    private Exception? _gateThrew;
    private CancellationToken _requestToken;
    private TaskCompletionSource _reached = null!;
    private TaskCompletionSource _letGo = null!;
    private TaskCompletionSource _requestCancelled = null!;
    private TaskCompletionSource _answered = null!;

    /// <summary>
    /// The probe served behind the gate, in Boot, its action always allowed and the only one not bound to its lease,
    /// with every log kept.
    /// </summary>
    [SetUp]
    public async Task SetUp()
    {
        _states = new CameraStates(TimeProvider.System);
        _logs = new RecordingLogs();
        _factory = new LoggerFactory([_logs]);
        _toolThrew = null;
        _gateThrew = null;
        _reached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _letGo = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _requestCancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _answered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var alwaysAllowed = new HashSet<DeviceAction> { NeverStale };
        var leaseBound = Enum.GetValues<DeviceAction>().Where(action => action != NeverStale).ToHashSet();
        var permissions = new CallPermissions(alwaysAllowed, leaseBound);
        HealthRegister.Source thermal = new(new PretendThermalSensor(), [DevicePart.ThermalSensor]);
        var register = new HealthRegister(DeviceProfile.Camera, [thermal], NullLogger<HealthRegister>.Instance);
        var gate = new ToolGate(_states, permissions, register, _factory.CreateLogger<ToolGate>());
        _mcp = await InMemoryMcp.StartAsync([ProbeTool()], [], filters: filters =>
        {
            filters.CallToolFilters.Add(Watch);
            filters.CallToolFilters.Add(gate.Guard);
        }, logs: _factory);
    }

    /// <summary>The server, the logs and the states' lease go with the test.</summary>
    [TearDown]
    public async Task TearDown()
    {
        await _mcp.DisposeAsync();
        _factory.Dispose();
        _logs.Dispose();
        _states.Dispose();
    }

    /// <summary>
    /// A part's failure after the state changed leaves as the one fixed message, and the gate logs the part's code
    /// once, at Warning, with no cut-off.
    /// </summary>
    [Test]
    public async Task APartsFailureAfterTheStateChanged_IsTheFixedFailure_LoggedAsItsCode()
    {
        _failure = _ => new PartFailedException(DevicePart.ThermalSensor, PartReason.NoResponse, Secret);

        var result = await CallAcrossAChangeAsync();

        var partFailed = new ToolPartFailedHoles(Probe.Wire(), PartReason.NoResponse.Wire());
        Assert.Multiple(() =>
        {
            AssertTheFixedFailure(result);
            Assert.That(GateLines().Select(line => (line.Level, line.Text)),
                Is.EqualTo(new[]
                {
                    (LogLevel.Warning, MessageText.Format(GateLogMessage.ToolPartFailed, partFailed))
                }));
        });
    }

    /// <summary>
    /// A cancellation neither the caller nor anything of the call's own asked for, thrown after the state changed,
    /// is a failure: the one fixed message, and the gate logs it, cleaned, with no cut-off.
    /// </summary>
    [Test]
    public async Task AStrayCancellationAfterTheStateChanged_IsAFailure()
    {
        _failure = _ => new OperationCanceledException(Secret);

        var result = await CallAcrossAChangeAsync();

        var failed = new ToolFailedHoles(Probe.Wire(), DiagnosticText.From(_toolThrew!));
        Assert.Multiple(() =>
        {
            AssertTheFixedFailure(result);
            Assert.That(GateLines().Select(line => (line.Level, line.Text)),
                Is.EqualTo(new[] { (LogLevel.Warning, MessageText.Format(GateLogMessage.ToolFailed, failed)) }));
        });
    }

    /// <summary>
    /// The state changes and the caller cancels too: the caller's cancellation still wins, as a fresh one on its own
    /// token, and the gate logs nothing.
    /// </summary>
    [Test]
    public async Task TheCallerCancelsAfterTheStateChanged_TheCallersCancellationWins()
    {
        _failure = token => new OperationCanceledException(Secret, token);
        using var cancel = new CancellationTokenSource();
        var call = _mcp.Client.CallToolAsync(Probe.Wire(), cancellationToken: cancel.Token).AsTask();
        await _reached.Task.WaitAsync(Patience);

        _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);
        await cancel.CancelAsync();
        await _requestCancelled.Task.WaitAsync(Patience);
        _letGo.SetResult();
        await _answered.Task.WaitAsync(Patience);

        var thrown = _gateThrew as OperationCanceledException;
        Assert.Multiple(() =>
        {
            Assert.That(async () => await call, Throws.InstanceOf<OperationCanceledException>());
            Assert.That(thrown, Is.Not.Null);
            Assert.That(thrown, Is.Not.SameAs(_toolThrew));
            Assert.That(thrown?.CancellationToken, Is.EqualTo(_requestToken));
            Assert.That(GateLines(), Is.Empty);
        });
    }

    /// <summary>Calls the probe, moves the camera out of Boot while the probe runs, then lets it fail.</summary>
    private async Task<CallToolResult> CallAcrossAChangeAsync()
    {
        var call = _mcp.Client.CallToolAsync(Probe.Wire()).AsTask();
        await _reached.Task.WaitAsync(Patience);

        _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);
        _letGo.SetResult();
        return await call.WaitAsync(Patience);
    }

    /// <summary>
    /// The caller read the SDK's words around the gate's one fixed message, the gate threw only that, and the call was
    /// never answered "ask again".
    /// </summary>
    private void AssertTheFixedFailure(CallToolResult result)
    {
        var expected = $"An error occurred invoking '{Probe.Wire()}': {MessageText.Template(GateToolMessage.ToolFailed)}";
        var cutOff = new CallCutOffHoles(Probe.Wire(), OperatingState.Boot);
        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(expected));
            Assert.That(_gateThrew, Is.TypeOf<ToolFailedException>());
            Assert.That(GateLines().Select(line => line.Text),
                Has.None.EqualTo(MessageText.Format(GateLogMessage.CallCutOff, cutOff)));
        });
    }

    /// <summary>The lines the gate itself logged.</summary>
    private List<LogEntry> GateLines() =>
        [.. _logs.Entries.Where(line => line.Category == typeof(ToolGate).FullName)];

    /// <summary>
    /// The filter outside the gate: notes the caller's token and when it is cancelled, and what the gate gave back.
    /// </summary>
    private McpRequestHandler<CallToolRequestParams, CallToolResult> Watch(
        McpRequestHandler<CallToolRequestParams, CallToolResult> next) =>
        async (call, cancellationToken) =>
        {
            _requestToken = cancellationToken;
            await using var noted = cancellationToken.Register(() => _requestCancelled.TrySetResult());
            try
            {
                return await next(call, cancellationToken);
            }
            catch (Exception thrown)
            {
                _gateThrew = thrown;
                throw;
            }
            finally
            {
                _answered.TrySetResult();
            }
        };

    /// <summary>The probe, a tool with the name of one of the device's.</summary>
    private McpServerTool ProbeTool()
    {
        var options = new McpServerToolCreateOptions { Name = Probe.Wire() };
        return McpServerTool.Create(RunProbeAsync, options);
    }

    /// <summary>
    /// Begins as every tool does, by finding its ticket, waits for the test to let it go, and fails as the test says,
    /// on the caller's token alone, as a never-stale action is never joined to its lease.
    /// </summary>
    private async Task<string> RunProbeAsync(
        RequestContext<CallToolRequestParams> call, CancellationToken cancellationToken)
    {
        if (!AdmittedCall.TryFindTicket(call, Probe, out _, out var notAdmitted))
            throw new McpException(notAdmitted);

        _reached.TrySetResult();
        await _letGo.Task;

        _toolThrew = _failure(cancellationToken);
        throw _toolThrew;
    }

    /// <summary>The one text block a result holds.</summary>
    private static string TextOf(CallToolResult result) => result.Content.OfType<TextContentBlock>().Single().Text;
}
