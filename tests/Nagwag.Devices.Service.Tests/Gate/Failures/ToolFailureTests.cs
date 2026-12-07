using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Gate.Failures;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.GateLog;
using Nagwag.Devices.Service.Messages.GateLog.Holes;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Tests.Gate.Failures;

/// <summary>
/// A call the gate let in that doesn't end as its tool answered: the caller's own cancellation comes back as a fresh
/// one on the caller's token, a change of state is answered "ask again", and any other failure leaves as one fixed
/// message. Nothing of the tool's own failure reaches the MCP SDK's log. A probe tool stands behind a real gate, in
/// Boot, and a filter outside the gate sees exactly what the gate gives back.
/// </summary>
public class ToolFailureTests
{
    private const DeviceTool Probe = DeviceTool.ThermalGetHotspots;

    /// <summary>Words only the tool's own failure carries, which no log of the SDK's may hold.</summary>
    private const string Secret = "the driver's key is at /etc/nagwag/device.pem";

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private CameraStates _states = null!;
    private RecordingLogs _logs = null!;
    private ILoggerFactory _factory = null!;
    private InMemoryMcp _mcp = null!;
    private Func<CancellationToken, Exception>? _failure;
    private Exception? _toolThrew;
    private Exception? _gateThrew;
    private CancellationToken _requestToken;
    private TaskCompletionSource _reached = null!;
    private TaskCompletionSource _letGo = null!;
    private TaskCompletionSource _requestCancelled = null!;
    private TaskCompletionSource _answered = null!;

    /// <summary>The probe served behind the gate, in Boot, with every log kept.</summary>
    [SetUp]
    public async Task SetUp()
    {
        _states = new CameraStates(TimeProvider.System);
        _logs = new RecordingLogs();
        _factory = new LoggerFactory([_logs]);
        _failure = null;
        _toolThrew = null;
        _gateThrew = null;
        _reached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _letGo = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _requestCancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _answered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var permissions = new CallPermissions(new HashSet<DeviceTool> { Probe });
        var register =
            new HealthRegister(DeviceProfile.Camera, new HashSet<DevicePart> { DevicePart.ThermalSensor }, []);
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
    /// The caller cancels: the gate ends the call with a fresh cancellation on the caller's own token, and nothing of
    /// the tool's.
    /// </summary>
    [Test]
    public async Task TheCallerCancels_TheCallEndsInAFreshCancellation_OnTheCallersToken()
    {
        _failure = joined => new OperationCanceledException(Secret, joined);
        using var cancel = new CancellationTokenSource();
        var call = _mcp.Client.CallToolAsync(Probe.Wire(), cancellationToken: cancel.Token).AsTask();
        await _reached.Task.WaitAsync(Patience);

        await cancel.CancelAsync();
        await _requestCancelled.Task.WaitAsync(Patience);
        _letGo.SetResult();
        await _answered.Task.WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(async () => await call, Throws.InstanceOf<OperationCanceledException>());
            AssertAFreshCancellationOnTheCallersToken();
            Assert.That(GateLines(), Is.Empty);
        });
    }

    /// <summary>
    /// The camera leaves the state the call was let in under: the caller reads "ask again", and the gate logs once
    /// which tool and state, with no exception.
    /// </summary>
    [Test]
    public async Task TheStateChanges_TheCallerIsToldToAskAgain_AndOneLineSaysWhichToolAndState()
    {
        _failure = joined => new OperationCanceledException(Secret, joined);
        var call = _mcp.Client.CallToolAsync(Probe.Wire()).AsTask();
        await _reached.Task.WaitAsync(Patience);

        _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);
        _letGo.SetResult();
        var result = await call.WaitAsync(Patience);

        var cutOff = new CallCutOffHoles(Probe.Wire(), OperatingState.Boot);
        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(MessageText.Template(GateMessage.StateChangedDuringCall)));
            Assert.That(_gateThrew, Is.Null);
            Assert.That(GateLines(), Has.Count.EqualTo(1));
            Assert.That(GateLines()[0].Level, Is.EqualTo(LogLevel.Information));
            Assert.That(GateLines()[0].Text, Is.EqualTo(MessageText.Format(GateLogMessage.CallCutOff, cutOff)));
            Assert.That(GateLines()[0].Exception, Is.Null);
            AssertTheSdkSawNothingOfTheFailure();
        });
    }

    /// <summary>The state changes and the caller cancels too: the caller's cancellation wins.</summary>
    [Test]
    public async Task BothCancel_TheCallersCancellationWins()
    {
        _failure = joined => new OperationCanceledException(Secret, joined);
        using var cancel = new CancellationTokenSource();
        var call = _mcp.Client.CallToolAsync(Probe.Wire(), cancellationToken: cancel.Token).AsTask();
        await _reached.Task.WaitAsync(Patience);

        _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);
        await cancel.CancelAsync();
        await _requestCancelled.Task.WaitAsync(Patience);
        _letGo.SetResult();
        await _answered.Task.WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(async () => await call, Throws.InstanceOf<OperationCanceledException>());
            AssertAFreshCancellationOnTheCallersToken();
            Assert.That(GateLines(), Is.Empty);
        });
    }

    /// <summary>
    /// A tool that says it was cancelled when neither the caller nor the state cancelled it has failed: the caller
    /// reads the one fixed message, and the gate logs the failure, cleaned.
    /// </summary>
    [Test]
    public async Task AStrayCancellation_IsAFailure()
    {
        _failure = _ => new OperationCanceledException(Secret);

        var result = await CallLetGoAsync();

        var failed = new ToolFailedHoles(Probe.Wire(), DiagnosticText.From(_toolThrew!));
        Assert.Multiple(() =>
        {
            AssertTheFixedFailure(result);
            Assert.That(GateLines().Select(line => line.Text),
                Is.EqualTo([MessageText.Format(GateLogMessage.ToolFailed, failed)]));
            Assert.That(GateLines()[0].Exception, Is.Null);
            AssertTheSdkSawNothingOfTheFailure();
        });
    }

    /// <summary>
    /// A part's failure leaves as the one fixed message, and the gate logs the tool and the part's code.
    /// </summary>
    [Test]
    public async Task APartsFailure_LeavesAsTheFixedMessage_AndIsLoggedAsItsCode()
    {
        _failure = _ => new PartFailedException(DevicePart.ThermalSensor, PartReason.NoResponse, Secret);

        var result = await CallLetGoAsync();

        var partFailed = new ToolPartFailedHoles(Probe.Wire(), PartReason.NoResponse.Wire());
        Assert.Multiple(() =>
        {
            AssertTheFixedFailure(result);
            Assert.That(GateLines().Select(line => line.Text),
                Is.EqualTo([MessageText.Format(GateLogMessage.ToolPartFailed, partFailed)]));
            Assert.That(GateLines()[0].Exception, Is.Null);
            AssertTheSdkSawNothingOfTheFailure();
        });
    }

    /// <summary>Any other failure leaves as the one fixed message, and the gate logs it, cleaned.</summary>
    [Test]
    public async Task AnyOtherFailure_LeavesAsTheFixedMessage_AndIsLoggedCleaned()
    {
        _failure = _ => new InvalidOperationException(Secret, new IOException(Secret));

        var result = await CallLetGoAsync();

        var failed = new ToolFailedHoles(Probe.Wire(), DiagnosticText.From(_toolThrew!));
        Assert.Multiple(() =>
        {
            AssertTheFixedFailure(result);
            Assert.That(GateLines().Select(line => line.Text),
                Is.EqualTo([MessageText.Format(GateLogMessage.ToolFailed, failed)]));
            Assert.That(GateLines()[0].Exception, Is.Null);
            AssertTheSdkSawNothingOfTheFailure();
        });
    }

    /// <summary>Calls the probe and lets it go at once, with nothing cancelled.</summary>
    private async Task<CallToolResult> CallLetGoAsync()
    {
        _letGo.SetResult();
        return await _mcp.Client.CallToolAsync(Probe.Wire()).AsTask().WaitAsync(Patience);
    }

    /// <summary>
    /// The caller read the SDK's words around the gate's one fixed message, and the gate threw only that.
    /// </summary>
    private void AssertTheFixedFailure(CallToolResult result)
    {
        var expected = $"An error occurred invoking '{Probe.Wire()}': {MessageText.Template(GateMessage.ToolFailed)}";
        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(expected));
            Assert.That(_gateThrew, Is.TypeOf<ToolFailedException>());
            Assert.That(_gateThrew?.InnerException, Is.Null);
        });
    }

    /// <summary>
    /// The gate threw a cancellation of its own, on the caller's token, holding nothing of the tool's.
    /// </summary>
    private void AssertAFreshCancellationOnTheCallersToken()
    {
        var thrown = _gateThrew as OperationCanceledException;
        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.Not.Null);
            Assert.That(thrown, Is.Not.SameAs(_toolThrew));
            Assert.That(thrown?.CancellationToken, Is.EqualTo(_requestToken));
            Assert.That(thrown?.InnerException, Is.Null);
            Assert.That(thrown?.Message, Does.Not.Contain(Secret));
        });
    }

    /// <summary>
    /// No line the SDK logged holds the tool's exception, its words or its stack, whether as the line's own exception
    /// or one inside it.
    /// </summary>
    private void AssertTheSdkSawNothingOfTheFailure()
    {
        var sdk = _logs.Entries
            .Where(line => line.Category.StartsWith("ModelContextProtocol", StringComparison.Ordinal))
            .ToList();
        var exceptions = sdk.SelectMany(line => line.Exceptions).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(exceptions, Has.None.SameAs(_toolThrew));
            Assert.That(exceptions.Select(exception => exception.ToString()), Has.None.Contain(Secret));
            Assert.That(exceptions.Select(exception => exception.ToString()),
                Has.None.Contain(nameof(RunProbeAsync)));
            Assert.That(sdk.Select(line => line.Text), Has.None.Contain(Secret));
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
    /// Waits for the test to let it go, then fails as the test says, on its call's token joined with its state's
    /// lease, as the camera's work and the speaker's turn do; or answers.
    /// </summary>
    private async Task<string> RunProbeAsync(
        RequestContext<CallToolRequestParams> call, CancellationToken cancellationToken)
    {
        var ticket = AdmittedCall.TicketOf(call)!;
        using var joined = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, ticket.Lease);
        _reached.TrySetResult();
        await _letGo.Task;

        if (_failure is null)
            return "ran";
        _toolThrew = _failure(joined.Token);
        throw _toolThrew;
    }

    /// <summary>The one text block a result holds.</summary>
    private static string TextOf(CallToolResult result) => result.Content.OfType<TextContentBlock>().Single().Text;
}
