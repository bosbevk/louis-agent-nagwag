using System.Diagnostics;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Gate.Failures;
using Nagwag.Devices.Service.Messages.Reads;
using Nagwag.Devices.Service.Messages.Reads.Holes;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Gate.Failures;
using Nagwag.Devices.Service.Tests.Health.Fakes;
using Nagwag.Devices.Service.Tests.State;

namespace Nagwag.Devices.Service.Tests.Gate;

/// <summary>
/// The read gate in front of every resources/read: a camera's picture is read in every state, an address nothing
/// serves is left to the SDK, a served resource the gate has no rule for is refused as not found and logged, and a
/// read that fails leaves as one fixed message, its failure kept in the device's own log.
/// </summary>
public class ReadGateTests
{
    /// <summary>The address of a resource served under a name the gate has no rule for.</summary>
    private const string Unruled = "nagwag://probe/secret";

    /// <summary>An address no resource here serves.</summary>
    private const string Unserved = "nagwag://elsewhere/nothing";

    /// <summary>The lights' reading's address, where the stand-ins that fail or wait are served.</summary>
    private const string Infrared = "nagwag://infrared";

    /// <summary>Words only a resource's failure carries, which no line of the SDK's may hold.</summary>
    private const string Secret = "<secret>";

    /// <summary>How long a test waits for the server to answer.</summary>
    private static readonly TimeSpan Patience = CameraScenario.Patience;

    private bool _unruledRead;
    private RecordingLogs _logs = null!;
    private LoggerFactory _factory = null!;
    private Exception? _gateThrew;
    private CancellationToken _requestToken;
    private TaskCompletionSource _reached = null!;
    private TaskCompletionSource _answered = null!;

    /// <summary>
    /// No test starts with the resource already read or a line already kept, since one instance runs every test.
    /// </summary>
    [SetUp]
    public void SetUp()
    {
        _unruledRead = false;
        _logs = new RecordingLogs();
        _factory = new LoggerFactory([_logs]);
        _gateThrew = null;
        _requestToken = CancellationToken.None;
        _reached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _answered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    /// <summary>The loggers and their lines go with the test.</summary>
    [TearDown]
    public void TearDown()
    {
        _factory.Dispose();
        _logs.Dispose();
    }

    /// <summary>
    /// A camera's picture, the device's health and the lights' reading may be read whatever state the camera is in.
    /// </summary>
    [Test]
    public void APictureTheHealthAndTheLights_AreReadable_InEveryState(
        [Values(DeviceResource.CameraFrame, DeviceResource.Health, DeviceResource.Infrared)] DeviceResource resource,
        [Values] OperatingState state) =>
        Assert.That(GateWith(CallPermissions.Camera).Allows(resource, state), Is.True);

    /// <summary>
    /// A watch's photos, whose address anybody can write, may be read exactly where a photo may be asked for: never in
    /// Boot, and in Watching only with the bench's picture switch on.
    /// </summary>
    [Test]
    public void AWatchsPhotos_AreReadable_OnlyWhereAPhotoMayBeAskedFor([Values] OperatingState state)
    {
        const DeviceResource photos = DeviceResource.CameraWatchPhotos;
        var withTheSwitch = CallPermissions.Camera.WithPicturesInWatching();

        Assert.Multiple(() =>
        {
            Assert.That(GateWith(CallPermissions.Camera).Allows(photos, state),
                Is.EqualTo(state is not (OperatingState.Boot or OperatingState.Watching)));
            Assert.That(GateWith(withTheSwitch).Allows(photos, state), Is.EqualTo(state is not OperatingState.Boot));
        });
    }

    /// <summary>
    /// A watch's photos asked for in a state that allows none aren't read: the reader hears not found, and the log
    /// says that it was the state.
    /// </summary>
    [Test]
    public async Task AWatchsPhotosInTheWrongState_AreRefusedAsNotFound_AndTheLogSaysWhy()
    {
        var logger = new RecordingLogger<ReadGate>();
        await using var gated = await ServedAsync(logger, UnruledResource("camera_watch_photos"));

        var refused = await RefusalAsync(gated.Client, Unruled);

        Assert.Multiple(() =>
        {
            Assert.That(_unruledRead, Is.False);
            Assert.That(refused.ErrorCode, Is.EqualTo(McpErrorCode.InvalidParams));
            Assert.That(logger.Lines, Is.EqualTo(new[]
            {
                (LogLevel.Warning,
                    $"{Unruled} may not be read while the camera is in boot, so it was answered as not found.")
            }));
        });
    }

    /// <summary>
    /// A read let in while photos were allowed waits, and by the time it could be answered the state allows none. The
    /// reader hears not found, and nothing of the photos.
    /// </summary>
    [Test]
    public async Task AWatchsPhotos_WhoseStateEndsWhileTheReadWaits_AreRefused()
    {
        var logger = new RecordingLogger<ReadGate>();
        using var states = new CameraStates(TimeProvider.System);
        states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);
        states.TryChange(StateInput.PresenceSensed(isNewVisit: true), out _);
        var gate = new ReadGate(states, CallPermissions.Camera, logger);
        var photos = McpServerResource.Create((RequestContext<ReadResourceRequestParams> _) =>
        {
            states.TryChange(StateInput.RequiredLost(afterFirstCheck: true), out var _);
            states.TryChange(StateInput.FaultCleared(), out var _);
            return Secret;
        }, new McpServerResourceCreateOptions { UriTemplate = Unruled, Name = "camera_watch_photos" });
        await using var gated = await InMemoryMcp.StartAsync([], [photos],
            filters: filters => filters.ReadResourceFilters.Add(gate.Guard));

        var refused = await RefusalAsync(gated.Client, Unruled);

        Assert.That(refused.ErrorCode, Is.EqualTo(McpErrorCode.InvalidParams));
        Assert.That(logger.Lines.Single().Text, Does.Contain("may not be read while the camera is in boot"));
    }

    /// <summary>
    /// An address nothing serves goes on to the SDK, which answers it exactly as it does with no gate, and nothing is
    /// logged.
    /// </summary>
    [Test]
    public async Task AnAddressNothingServes_IsLeftToTheSdk()
    {
        var logger = new RecordingLogger<ReadGate>();
        await using var gated = await ServedAsync(logger, UnruledResource());
        await using var ungated = await InMemoryMcp.StartAsync([], [UnruledResource()]);

        var answered = await RefusalAsync(gated.Client, Unserved);
        var sdkAnswers = await RefusalAsync(ungated.Client, Unserved);

        Assert.Multiple(() =>
        {
            Assert.That(answered.ErrorCode, Is.EqualTo(sdkAnswers.ErrorCode));
            Assert.That(answered.Message, Is.EqualTo(sdkAnswers.Message));
            Assert.That(logger.Lines, Is.Empty);
        });
    }

    /// <summary>
    /// A served resource under a name the gate has no rule for is never read: the reader hears the SDK's own
    /// not-found, and the service logs a warning naming its address.
    /// </summary>
    [Test]
    public async Task AServedResourceWithNoRule_IsRefusedAsNotFound_AndLogged()
    {
        var logger = new RecordingLogger<ReadGate>();
        await using var gated = await ServedAsync(logger, UnruledResource());
        var notFound = new ResourceNotFoundHoles(Unruled);
        var noRule = new NoReadRuleHoles(Unruled);

        var refused = await RefusalAsync(gated.Client, Unruled);

        Assert.Multiple(() =>
        {
            Assert.That(_unruledRead, Is.False);
            Assert.That(refused.ErrorCode, Is.EqualTo(McpErrorCode.InvalidParams));
            // The client puts its own words in front of the server's.
            Assert.That(refused.Message, Does.EndWith(MessageText.Format(ReadToolMessage.ResourceNotFound, notFound)));
            Assert.That(logger.Lines,
                Is.EqualTo(new[] { (LogLevel.Warning, MessageText.Format(ReadMessage.NoReadRule, noRule)) }));
        });
    }

    /// <summary>
    /// An address nothing serves is the SDK's alone to log: the gate writes nothing, and the SDK its own not-found.
    /// </summary>
    [Test]
    public async Task AnAddressNothingServes_IsLoggedByTheSdkAlone()
    {
        await using var gated = await LoggedAsync(UnruledResource());

        await RefusalAsync(gated.Client, Unserved);
        await _answered.Task.WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(ReadGateLines(), Is.Empty);
            AssertTheSdkLoggedTheNotFound(Unserved);
        });
    }

    /// <summary>
    /// A read refused for want of a rule is logged once by the gate, and by the SDK as its own not-found, holding only
    /// the not-found's words.
    /// </summary>
    [Test]
    public async Task AReadWithNoRule_IsLoggedOnceByTheGate_AndByTheSdkAsItsNotFound()
    {
        await using var gated = await LoggedAsync(UnruledResource());
        var noRule = new NoReadRuleHoles(Unruled);

        await RefusalAsync(gated.Client, Unruled);
        await _answered.Task.WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(ReadGateLines(),
                Is.EqualTo(new[] { (LogLevel.Warning, MessageText.Format(ReadMessage.NoReadRule, noRule)) }));
            AssertTheSdkLoggedTheNotFound(Unruled);
        });
    }

    /// <summary>A part's fault in a read leaves as the fixed message, and the gate logs the fault's code.</summary>
    [Test]
    public async Task APartsFailure_LeavesAsTheFixedMessage_LoggedByItsCode()
    {
        var failure = new PartFailedException(DevicePart.InfraredLights, PartReason.NoResponse, Secret);
        var partFailed = new ReadPartFailedHoles(Infrared, PartReason.NoResponse.Wire());

        await AssertLeftAsTheFixedMessageAsync(failure, MessageText.Format(ReadMessage.ReadPartFailed, partFailed));
    }

    /// <summary>Any other failure in a read leaves as the fixed message, and the gate logs it cleaned.</summary>
    [Test]
    public async Task AnyOtherFailure_LeavesAsTheFixedMessage_LoggedCleaned()
    {
        var failure = new InvalidOperationException(Secret);
        var failed = new ReadFailedHoles(Infrared, DiagnosticText.From(failure));

        await AssertLeftAsTheFixedMessageAsync(failure, MessageText.Format(ReadMessage.ReadFailed, failed));
    }

    /// <summary>
    /// A read its caller cancels ends in a cancellation on the read's own token, with no line of the gate's and no
    /// failed read.
    /// </summary>
    [Test]
    public async Task AReadItsCallerCancels_EndsAsACancellation_WithNoLineOfTheGates()
    {
        await using var gated = await LoggedAsync(WaitingResource());
        using var cancel = new CancellationTokenSource();
        var read = gated.Client.ReadResourceAsync(Infrared, cancellationToken: cancel.Token).AsTask();
        await _reached.Task.WaitAsync(Patience);

        await cancel.CancelAsync();
        await _answered.Task.WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(async () => await read, Throws.InstanceOf<OperationCanceledException>());
            Assert.That((_gateThrew as OperationCanceledException)?.CancellationToken, Is.EqualTo(_requestToken));
            Assert.That(ReadGateLines(), Is.Empty);
            Assert.That(_logs.Entries.SelectMany(line => line.Exceptions), Has.None.TypeOf<ReadFailedException>());
        });
    }

    /// <summary>
    /// A resource is known only by its exact contract name: one served as "Health" or "CameraFrame", another case or
    /// a name the settings parser would take, is refused as not found, while one served as "health" is read.
    /// </summary>
    [TestCase("Health", false)]
    [TestCase("CameraFrame", false)]
    [TestCase("health", true)]
    public async Task AResource_IsKnownOnlyByItsExactName(string name, bool read)
    {
        var logger = new RecordingLogger<ReadGate>();
        await using var gated = await ServedAsync(logger, UnruledResource(name));

        var answered = await TryReadAsync(gated.Client, Unruled);

        Assert.Multiple(() =>
        {
            Assert.That(_unruledRead, Is.EqualTo(read));
            Assert.That(answered, read ? Is.Null : Is.Not.Null);
        });
    }

    /// <summary>The whole service runs every read through the gate: a resource it has no rule for isn't read.</summary>
    [Test]
    public async Task TheService_RefusesAServedResourceWithNoRule()
    {
        await using var scenario = CameraScenario.Serving(UnruledResource());
        await scenario.StartWatchingAsync();

        var refused = await RefusalAsync(scenario.Client, Unruled);

        Assert.Multiple(() =>
        {
            Assert.That(_unruledRead, Is.False);
            Assert.That(refused.ErrorCode, Is.EqualTo(McpErrorCode.InvalidParams));
        });
    }

    /// <summary>
    /// A picture taken in Recovery is read there, and still read once the camera is back in Watching: its stamp
    /// keeps the state and the generation it was taken under.
    /// </summary>
    [Test]
    public async Task AFrameTakenInRecovery_IsStillRead_BackInWatching()
    {
        await using var scenario = new CameraScenario();
        await scenario.StartInDetectionAsync();
        scenario.Presence.Sense(new PresenceReading(new RadarReading(false, 0), new HeatReading(false)));
        await scenario.PassTimeAsync(TimeSpan.FromSeconds(11));
        await scenario.UntilAsync(OperatingState.Recovery);
        var inRecovery = scenario.States.Ticket;

        var taken = await scenario.Client.CallToolAsync(DeviceTool.CameraCaptureFrame.Wire()).AsTask()
            .WaitAsync(Patience);
        var link = taken.Content.OfType<ResourceLinkBlock>().Single();
        var readInRecovery = await ReadAsync(scenario.Client, link.Uri);
        await scenario.PassTimeAsync(TimeSpan.FromSeconds(31));
        await scenario.UntilAsync(OperatingState.Watching);
        var readInWatching = await ReadAsync(scenario.Client, link.Uri);

        Assert.That(scenario.FrameAddress.TryRead(link.Uri, out var id), Is.True);
        Assert.That(scenario.Frames.TryFindStamp(id, out var stamp), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(readInWatching, Is.EqualTo(readInRecovery));
            Assert.That(readInRecovery, Is.Not.Empty);
            Assert.That(stamp,
                Is.EqualTo(new FrameStamp(OperatingState.Recovery, inRecovery.Generation, IsAdjusted: false)));
        });
    }

    /// <summary>
    /// A server with these resources behind a read gate that logs here, on a camera in Boot, and a client joined to
    /// it.
    /// </summary>
    private static Task<InMemoryMcp> ServedAsync(RecordingLogger<ReadGate> logger, McpServerResource resource)
    {
        var gate = new ReadGate(new CameraStates(TimeProvider.System), CallPermissions.Camera, logger);
        return InMemoryMcp.StartAsync([], [resource], filters: filters => filters.ReadResourceFilters.Add(gate.Guard));
    }

    /// <summary>A read gate that goes by these permissions, for a test that only asks it.</summary>
    private static ReadGate GateWith(CallPermissions permissions) =>
        new(new CameraStates(TimeProvider.System), permissions, new RecordingLogger<ReadGate>());

    /// <summary>
    /// A server with this resource behind a read gate, both logging here, with a filter outside the gate that notes
    /// the read's token and what the gate threw, and a client joined to it.
    /// </summary>
    private Task<InMemoryMcp> LoggedAsync(McpServerResource resource)
    {
        var gate = new ReadGate(new CameraStates(TimeProvider.System), CallPermissions.Camera,
            _factory.CreateLogger<ReadGate>());
        return InMemoryMcp.StartAsync([], [resource], filters: filters =>
        {
            filters.ReadResourceFilters.Add(Watch);
            filters.ReadResourceFilters.Add(gate.Guard);
        }, logs: _factory);
    }

    /// <summary>
    /// The filter outside the gate: notes the read's token and what the gate threw, and when it answered.
    /// </summary>
    private McpRequestHandler<ReadResourceRequestParams, ReadResourceResult> Watch(
        McpRequestHandler<ReadResourceRequestParams, ReadResourceResult> next) =>
        async (read, cancellationToken) =>
        {
            _requestToken = cancellationToken;
            try
            {
                return await next(read, cancellationToken);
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

    /// <summary>
    /// The caller read the fixed message at the internal-error code, the gate logged this one line at Warning with no
    /// exception, and nothing of the failure reached the SDK's log.
    /// </summary>
    private async Task AssertLeftAsTheFixedMessageAsync(Exception failure, string gateLine)
    {
        await using var gated = await LoggedAsync(FailingResource(failure));

        var failed = await RefusalAsync(gated.Client, Infrared);
        await _answered.Task.WaitAsync(Patience);

        var sdk = SdkLines();
        var sdkExceptions = sdk.SelectMany(line => line.Exceptions).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(failed.ErrorCode, Is.EqualTo(McpErrorCode.InternalError));
            Assert.That(failed.Message, Does.EndWith(MessageText.Template(ReadToolMessage.ReadFailed)));
            Assert.That(ReadGateLines(), Is.EqualTo(new[] { (LogLevel.Warning, gateLine) }));
            Assert.That(ReadGateEntries().Select(line => line.Exception), Has.All.Null);
            Assert.That(_gateThrew, Is.TypeOf<ReadFailedException>());
            Assert.That(_gateThrew?.InnerException, Is.Null);
            Assert.That(sdkExceptions, Has.Some.TypeOf<ReadFailedException>());
            Assert.That(sdkExceptions, Has.None.TypeOf(failure.GetType()));
            Assert.That(sdkExceptions.Select(exception => exception.ToString()), Has.None.Contain(Secret));
            Assert.That(sdk.Select(line => line.Text), Has.None.Contain(Secret));
        });
    }

    /// <summary>
    /// The SDK logged its own not-found for this address as it does with no gate: one error naming the read and one
    /// warning that the request failed, whose time taken differs each run, each holding the not-found alone.
    /// </summary>
    private void AssertTheSdkLoggedTheNotFound(string uri)
    {
        var sdk = SdkLines().Where(line => line.Level >= LogLevel.Warning).ToList();
        var notFound = new ResourceNotFoundHoles(uri);
        var thrown = (typeof(McpProtocolException), MessageText.Format(ReadToolMessage.ResourceNotFound, notFound));
        Assert.That(sdk.Select(line => line.Level), Is.EqualTo(new[] { LogLevel.Error, LogLevel.Warning }));
        Assert.Multiple(() =>
        {
            Assert.That(sdk[0].Text, Is.EqualTo($"ReadResource \"{uri}\" threw an unhandled exception."));
            Assert.That(sdk[1].Text, Does.Contain("method 'resources/read' request handler failed in "));
            Assert.That(sdk.SelectMany(line => line.Exceptions).Select(inner => (inner.GetType(), inner.Message)),
                Is.EqualTo(new[] { thrown, thrown }));
        });
    }

    /// <summary>The lines the read gate itself logged.</summary>
    private List<LogEntry> ReadGateEntries() =>
        [.. _logs.Entries.Where(line => line.Category == typeof(ReadGate).FullName)];

    /// <summary>The read gate's lines, each its level and its words.</summary>
    private List<(LogLevel, string)> ReadGateLines() => [.. ReadGateEntries().Select(line => (line.Level, line.Text))];

    /// <summary>The lines the MCP SDK logged.</summary>
    private List<LogEntry> SdkLines() =>
        [.. _logs.Entries.Where(line => line.Category.StartsWith("ModelContextProtocol", StringComparison.Ordinal))];

    /// <summary>
    /// A stand-in served at the lights' reading's address, under its name, that fails with this when read.
    /// </summary>
    private static McpServerResource FailingResource(Exception failure)
    {
        Func<RequestContext<ReadResourceRequestParams>, string> read = _ => throw failure;
        return McpServerResource.Create(read, InfraredOptions());
    }

    /// <summary>
    /// A stand-in served at the lights' reading's address, under its name, that says it was reached and waits until
    /// its read is cancelled.
    /// </summary>
    private McpServerResource WaitingResource()
    {
        Func<RequestContext<ReadResourceRequestParams>, CancellationToken, Task<string>> read =
            async (_, cancellationToken) =>
            {
                _reached.TrySetResult();
                await Task.Delay(Timeout.Infinite, cancellationToken);
                return Secret;
            };
        return McpServerResource.Create(read, InfraredOptions());
    }

    /// <summary>The lights' reading's address and its contract name, which the gate lets read in every state.</summary>
    private static McpServerResourceCreateOptions InfraredOptions() =>
        new()
        {
            UriTemplate = Infrared,
            Name = DeviceResource.Infrared.Wire()
        };

    /// <summary>
    /// A resource served under this name, a name no rule names unless a test says so, which notes a read.
    /// </summary>
    private McpServerResource UnruledResource(string name = "probe_resource")
    {
        var options = new McpServerResourceCreateOptions
        {
            UriTemplate = Unruled,
            Name = name
        };
        return McpServerResource.Create(
            (RequestContext<ReadResourceRequestParams> _) =>
            {
                _unruledRead = true;
                return "secret";
            },
            options);
    }

    /// <summary>The refusal a read answers; a read that is let through fails the test.</summary>
    private static async Task<McpProtocolException> RefusalAsync(McpClient client, string uri)
    {
        try
        {
            await client.ReadResourceAsync(uri).AsTask().WaitAsync(Patience);
        }
        catch (McpProtocolException refused)
        {
            return refused;
        }

        Assert.Fail($"{uri} was read");
        throw new UnreachableException();
    }

    /// <summary>The refusal a read answers, or none when it was read.</summary>
    private static async Task<McpProtocolException?> TryReadAsync(McpClient client, string uri)
    {
        try
        {
            await client.ReadResourceAsync(uri).AsTask().WaitAsync(Patience);
            return null;
        }
        catch (McpProtocolException refused)
        {
            return refused;
        }
    }

    /// <summary>The picture's bytes a read answers.</summary>
    private static async Task<byte[]> ReadAsync(McpClient client, string uri)
    {
        var read = await client.ReadResourceAsync(uri).AsTask().WaitAsync(Patience);
        return ((BlobResourceContents)read.Contents.Single()).DecodedData.ToArray();
    }
}
