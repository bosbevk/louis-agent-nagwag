using System.Diagnostics;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Messages.Reads;
using Nagwag.Devices.Service.Messages.Reads.Holes;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Health.Fakes;
using Nagwag.Devices.Service.Tests.State;

namespace Nagwag.Devices.Service.Tests.Gate;

/// <summary>
/// The read gate in front of every resources/read: a camera's picture is read in every state, an address nothing
/// serves is left to the SDK, and a served resource the gate has no rule for is refused as not found and logged.
/// </summary>
public class ReadGateTests
{
    /// <summary>The address of a resource served under a name the gate has no rule for.</summary>
    private const string Unruled = "nagwag://probe/secret";

    /// <summary>An address no resource here serves.</summary>
    private const string Unserved = "nagwag://elsewhere/nothing";

    /// <summary>How long a test waits for the server to answer.</summary>
    private static readonly TimeSpan Patience = CameraScenario.Patience;

    private bool _unruledRead;

    /// <summary>No test starts with the resource already read, since one instance runs every test.</summary>
    [SetUp]
    public void SetUp() => _unruledRead = false;

    /// <summary>A camera's picture may be read whatever state the camera is in.</summary>
    [Test]
    public void ACameraFrame_IsReadable_InEveryState([Values] OperatingState state) =>
        Assert.That(ReadGate.Allows(DeviceResource.CameraFrame, state), Is.True);

    /// <summary>The device's health may be read whatever state the camera is in, Fault above all.</summary>
    [Test]
    public void TheHealth_IsReadable_InEveryState([Values] OperatingState state) =>
        Assert.That(ReadGate.Allows(DeviceResource.Health, state), Is.True);

    /// <summary>The lights' reading may be read whatever state the camera is in.</summary>
    [Test]
    public void TheLightsReading_IsReadable_InEveryState([Values] OperatingState state) =>
        Assert.That(ReadGate.Allows(DeviceResource.Infrared, state), Is.True);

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
            Assert.That(stamp, Is.EqualTo(new FrameStamp(OperatingState.Recovery, inRecovery.Generation)));
        });
    }

    /// <summary>
    /// A server with these resources behind a read gate that logs here, on a camera in Boot, and a client joined to
    /// it.
    /// </summary>
    private static Task<InMemoryMcp> ServedAsync(RecordingLogger<ReadGate> logger, McpServerResource resource)
    {
        var gate = new ReadGate(new CameraStates(TimeProvider.System), logger);
        return InMemoryMcp.StartAsync([], [resource], filters: filters => filters.ReadResourceFilters.Add(gate.Guard));
    }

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
