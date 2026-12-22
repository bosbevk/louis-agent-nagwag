using System.Text.Json;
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
using Nagwag.Devices.Service.Messages.Gate.Holes.Arguments;
using Nagwag.Devices.Service.Messages.GateLog;
using Nagwag.Devices.Service.Messages.GateLog.Holes;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Gate.Failures.PartsDown;

namespace Nagwag.Devices.Service.Tests.Gate.Failures;

/// <summary>
/// A call the gate let in that doesn't end as its tool answered: the caller's own cancellation comes back as a fresh
/// one on the caller's token, a change of state is answered "ask again", and any other failure leaves as one fixed
/// message. A failure before the tool began is the call's: its caller is asked to check its arguments, and the SDK's
/// own protocol error is left to the SDK. Nothing of the tool's own failure reaches the MCP SDK's log. A probe tool
/// stands behind a real gate, in Boot, and a filter outside the gate sees exactly what the gate gives back.
/// </summary>
public class ToolFailureTests
{
    private const DeviceTool Probe = DeviceTool.ThermalGetHotspots;

    /// <summary>A tool the gate always lets in, which no tool on the server answers.</summary>
    private const DeviceTool Unserved = DeviceTool.AudioSpeak;

    /// <summary>Words only the tool's own failure carries, which no log of the SDK's may hold.</summary>
    private const string Secret = "the driver's key is at /etc/nagwag/device.pem";

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private CameraStates _states = null!;
    private RecordingLogs _logs = null!;
    private ILoggerFactory _factory = null!;
    private InMemoryMcp _mcp = null!;
    private Func<CancellationToken, Exception>? _failure;
    private bool _begins;
    private bool _ticketLost;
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
        _begins = true;
        _ticketLost = false;
        _toolThrew = null;
        _gateThrew = null;
        _reached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _letGo = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _requestCancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _answered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var alwaysAllowed = new HashSet<DeviceAction>
        {
            DeviceAction.ThermalGetHotspots,
            DeviceAction.AudioSpeak
        };
        var leaseBound = Enum.GetValues<DeviceAction>().ToHashSet();
        var permissions = new CallPermissions(alwaysAllowed, leaseBound);
        HealthRegister.Source thermal = new(new PretendThermalSensor(), [DevicePart.ThermalSensor]);
        var register = new HealthRegister(DeviceProfile.Camera, [thermal], NullLogger<HealthRegister>.Instance);
        await register.RefreshAsync(CancellationToken.None);
        var gate = new ToolGate(_states, permissions, register, _factory.CreateLogger<ToolGate>());
        _mcp = await InMemoryMcp.StartAsync([ProbeTool()], [], filters: filters =>
        {
            filters.CallToolFilters.Add(Watch);
            filters.CallToolFilters.Add(gate.Guard);
            filters.CallToolFilters.Add(LoseTheTicket);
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

        AssertToldToAskAgain(result);
    }

    /// <summary>
    /// A tool refused for a state already changed, as a turn is before the old lease is cancelled, throws a
    /// cancellation on that lease while it still reads as live: the caller is still told to ask again.
    /// </summary>
    [Test]
    public async Task ACancellationOnTheLeaseBeforeItEnds_TheCallerIsToldToAskAgain()
    {
        var lease = _states.Ticket.Lease;
        _failure = _ => new OperationCanceledException(Secret, lease);

        AssertToldToAskAgain(await CallLetGoAsync());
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

    /// <summary>
    /// A failure before the tool began is the call's: the caller is asked to check its arguments, by the tool's own
    /// name, and the gate logs one Information line, cleaned, with no exception.
    /// </summary>
    [Test]
    public async Task AFailureBeforeTheToolBegan_AsksTheCallerToCheckItsArguments()
    {
        _begins = false;
        _failure = _ => new JsonException(Secret);

        var result = await CallLetGoAsync();

        AssertTheArgumentsAskedFor(result);
    }

    /// <summary>
    /// A change of state can't have cut off a tool that never began, so a failure before it is still the call's.
    /// </summary>
    [Test]
    public async Task TheStateChangesBeforeTheToolBegan_ItIsStillTheArguments()
    {
        _begins = false;
        _failure = _ => new JsonException(Secret);
        var call = _mcp.Client.CallToolAsync(Probe.Wire()).AsTask();
        await _reached.Task.WaitAsync(Patience);

        _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);
        _letGo.SetResult();
        var result = await call.WaitAsync(Patience);

        AssertTheArgumentsAskedFor(result);
    }

    /// <summary>The caller cancels a call whose tool never began: the caller's cancellation still wins.</summary>
    [Test]
    public async Task TheCallerCancelsBeforeTheToolBegan_TheCallersCancellationWins()
    {
        _begins = false;
        _failure = _ => new JsonException(Secret);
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

    /// <summary>The SDK's own protocol error before the tool began is left to the SDK, as it threw it.</summary>
    [Test]
    public void AProtocolErrorBeforeTheToolBegan_IsLeftToTheSdk()
    {
        _begins = false;
        _failure = _ => new McpProtocolException(Secret, McpErrorCode.InvalidParams);
        _letGo.SetResult();

        var thrown = Assert.CatchAsync(async () => await _mcp.Client.CallToolAsync(Probe.Wire()));

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.TypeOf<McpProtocolException>());
            Assert.That((thrown as McpProtocolException)?.ErrorCode, Is.EqualTo(McpErrorCode.InvalidParams));
            Assert.That(_gateThrew, Is.SameAs(_toolThrew));
            Assert.That(GateLines(), Is.Empty);
        });
    }

    /// <summary>
    /// A tool the gate lets in that no tool answers stays the SDK's protocol error, never a tool result.
    /// </summary>
    [Test]
    public void AnUnknownTool_StaysAProtocolError()
    {
        var thrown = Assert.CatchAsync(async () => await _mcp.Client.CallToolAsync(Unserved.Wire()));

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.TypeOf<McpProtocolException>());
            Assert.That((thrown as McpProtocolException)?.ErrorCode, Is.EqualTo(McpErrorCode.InvalidParams));
            Assert.That(thrown?.Message, Does.Contain("Unknown tool"));
            Assert.That(GateLines(), Is.Empty);
        });
    }

    /// <summary>
    /// A tool that began and found no ticket failed on the device: its failure is never taken for the caller's
    /// arguments.
    /// </summary>
    [Test]
    public async Task AToolThatBeganWithNoTicket_IsTheDevicesFailure()
    {
        _ticketLost = true;

        var result = await CallLetGoAsync();

        var failed = new ToolFailedHoles(Probe.Wire(), DiagnosticText.From(_toolThrew!));
        Assert.Multiple(() =>
        {
            AssertTheFixedFailure(result);
            Assert.That(GateLines().Select(line => line.Text),
                Is.EqualTo([MessageText.Format(GateLogMessage.ToolFailed, failed)]));
            AssertTheSdkSawNothingOfTheFailure();
        });
    }

    /// <summary>
    /// The caller was asked to check its arguments by the tool's own name, the gate logged it once at Information,
    /// cleaned and with no exception, and the SDK logged nothing of it.
    /// </summary>
    private void AssertTheArgumentsAskedFor(CallToolResult result)
    {
        var unreadable = new ArgumentsUnreadableHoles(Probe.Wire());
        var notRead = new ArgumentsNotReadHoles(Probe.Wire(), DiagnosticText.From(_toolThrew!));
        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result),
                Is.EqualTo(MessageText.Format(GateToolMessage.ArgumentsUnreadable, unreadable)));
            Assert.That(_gateThrew, Is.Null);
            Assert.That(GateLines().Select(line => line.Text),
                Is.EqualTo([MessageText.Format(GateLogMessage.ArgumentsNotRead, notRead)]));
            Assert.That(GateLines().Select(line => line.Level), Is.EqualTo([LogLevel.Information]));
            Assert.That(GateLines().Select(line => line.Exception), Is.EqualTo(new Exception?[] { null }));
            AssertTheSdkSawNothingOfTheFailure();
        });
    }

    /// <summary>
    /// The caller read "ask again", and the gate logged once, at Information, which tool and state, with no exception,
    /// and threw nothing; the SDK logged nothing of the failure.
    /// </summary>
    private void AssertToldToAskAgain(CallToolResult result)
    {
        var cutOff = new CallCutOffHoles(Probe.Wire(), OperatingState.Boot);
        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(MessageText.Template(GateToolMessage.StateChangedDuringCall)));
            Assert.That(_gateThrew, Is.Null);
            Assert.That(GateLines(), Has.Count.EqualTo(1));
            Assert.That(GateLines()[0].Level, Is.EqualTo(LogLevel.Information));
            Assert.That(GateLines()[0].Text, Is.EqualTo(MessageText.Format(GateLogMessage.CallCutOff, cutOff)));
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
        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(FixedFailure.TextFor(Probe)));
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
    /// The filter inside the gate: when the test says so, takes the call's ticket away before its tool runs.
    /// </summary>
    private McpRequestHandler<CallToolRequestParams, CallToolResult> LoseTheTicket(
        McpRequestHandler<CallToolRequestParams, CallToolResult> next) =>
        (call, cancellationToken) =>
        {
            if (_ticketLost)
                call.Items.Clear();
            return next(call, cancellationToken);
        };

    /// <summary>
    /// Begins as every tool does, by finding its ticket, unless the test says it fails before it began, as when its
    /// arguments can't be read. Then waits for the test to let it go, and fails as the test says, on its call's token
    /// joined with its state's lease, as the camera's work and the speaker's turn do; or answers.
    /// </summary>
    private async Task<string> RunProbeAsync(
        RequestContext<CallToolRequestParams> call, CancellationToken cancellationToken)
    {
        // A tool with no ticket fails as every tool does, and what it threw is kept for the test.
        StateTicket? ticket = null;
        try
        {
            if (_begins)
                ticket = AdmittedCall.TicketFor(call, Probe);
        }
        catch (InvalidOperationException noTicket)
        {
            _toolThrew = noTicket;
            throw;
        }

        ticket ??= AdmittedCall.TicketOf(call)!;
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
