using System.Diagnostics;
using Microsoft.Extensions.Time.Testing;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Frames;

namespace Nagwag.Devices.Service.Tests.Frames;

/// <summary>
/// The camera's pictures are read through MCP's resources/read, from our own resource, through a real client and
/// server joined in memory. A picture held answers its bytes; every other address answers not found, as the SDK
/// answers an address no resource matches, under whichever protocol version the two sides agreed.
/// </summary>
public class FrameResourceTests
{
    private const string AgreedBefore2026 = "2025-11-25";

    /// <summary>The stamp every picture here is kept with; reading one back doesn't look at it.</summary>
    private static readonly FrameStamp Stamp = new(OperatingState.Detection, 1, IsAdjusted: false);

    private FakeTimeProvider _clock = null!;
    private FrameStore _store = null!;
    private readonly FrameAddress _address = new("gate-camera");

    /// <summary>How an address may find no picture: wrong in itself, or right for one the store doesn't hold.</summary>
    public enum Missing
    {
        AQueryAdded,
        ATrailingSlash,
        TheSchemeInCapitals,
        AnotherDevice,
        AGuessedId,
        PushedOut,
        PastTenMinutes
    }

    /// <summary>A store with the real limits, on a clock that moves only when a test moves it.</summary>
    [SetUp]
    public void SetUp()
    {
        _clock = new FakeTimeProvider();
        _store = new FrameStore(FrameLimits.Default, _clock);
    }

    /// <summary>The store's timer goes with it.</summary>
    [TearDown]
    public void TearDown() => _store.Dispose();

    /// <summary>A server given the frame resource tells the client it serves resources.</summary>
    [Test]
    public async Task TheServer_DeclaresResources()
    {
        await using var mcp = await ServedAsync();

        Assert.That(mcp.Client.ServerCapabilities.Resources, Is.Not.Null);
    }

    /// <summary>
    /// The resource is listed once, under the contract's name for a camera's picture, as a template with this
    /// device's id written in and the picture's type, and never as a resource of its own.
    /// </summary>
    [Test]
    public async Task TheTemplate_IsListed_AndNoResourceIs()
    {
        await using var mcp = await ServedAsync();

        var templates = await mcp.Client.ListResourceTemplatesAsync();
        var resources = await mcp.Client.ListResourcesAsync();

        Assert.That(templates, Has.Count.EqualTo(1));
        Assert.Multiple(() =>
        {
            Assert.That(templates[0].Name, Is.EqualTo("camera_frame"));
            Assert.That(templates[0].UriTemplate, Is.EqualTo("nagwag://camera/gate-camera/frames/{captureId}"));
            Assert.That(templates[0].MimeType, Is.EqualTo("image/jpeg"));
            Assert.That(resources, Is.Empty);
        });
    }

    /// <summary>A read reaches a resource's own match and read with the address just as the client sent it.</summary>
    [Test]
    public async Task ARead_ReachesTheResourcesOwnMatchAndRead_WithTheAddressAsSent()
    {
        var recording = new RecordingResource();
        await using var mcp = await InMemoryMcp.StartAsync([], [recording]);
        const string sent = "nagwag://camera/gate-camera/frames/AAAAAAAAAAAAAAAAAAAAAA";

        await mcp.Client.ReadResourceAsync(sent);

        Assert.That(recording.Matched, Is.EqualTo(new[] { sent }));
        Assert.That(recording.Read, Is.EqualTo(new[] { sent }));
    }

    /// <summary>A picture held is read as one blob of its own bytes, marked a JPEG, and read the same again.</summary>
    [Test]
    public async Task AKeptPicture_IsReadAsItsOwnBytes_Twice()
    {
        byte[] jpeg = [0xFF, 0xD8, 0x01, 0x02, 0x03];
        var id = Keep(jpeg);
        await using var mcp = await ServedAsync();
        var uri = _address.Write(id);

        var first = await mcp.Client.ReadResourceAsync(uri);
        var second = await mcp.Client.ReadResourceAsync(uri);

        foreach (var read in new[] { first, second })
        {
            var blob = (BlobResourceContents)read.Contents.Single();
            Assert.That(blob.Uri, Is.EqualTo(uri));
            Assert.That(blob.MimeType, Is.EqualTo("image/jpeg"));
            Assert.That(blob.DecodedData.ToArray(), Is.EqualTo(jpeg));
        }
    }

    /// <summary>
    /// Every address that finds no picture answers exactly what the SDK answers an address no resource matches: its
    /// code for the version agreed, -32602 from 2026-07-28 and -32002 before, and its words.
    /// </summary>
    [Test]
    public async Task AnAddressThatFindsNoPicture_IsNotFound_AsTheSdkAnswers(
        [Values] Missing missing, [Values(null, AgreedBefore2026)] string? asked)
    {
        var uri = AddressFor(missing);
        var client = new McpClientOptions { ProtocolVersion = asked };
        await using var mcp = await InMemoryMcp.StartAsync([], [new FrameResource(_store, _address)], client);
        await using var noMatch = await InMemoryMcp.StartAsync([], [new NeverMatches()], client);

        var answered = await RefusalAsync(mcp.Client, uri);
        var sdkAnswers = await RefusalAsync(noMatch.Client, uri);

        Assert.That((int)answered.ErrorCode, Is.EqualTo(asked is null ? -32602 : -32002));
        Assert.That(answered.ErrorCode, Is.EqualTo(sdkAnswers.ErrorCode));
        Assert.That(answered.Message, Is.EqualTo(sdkAnswers.Message));
    }

    /// <summary>The address the test reads, after setting the store up so that it finds no picture, as asked.</summary>
    private string AddressFor(Missing missing)
    {
        var kept = Keep();
        var held = _address.Write(kept);
        return missing switch
        {
            Missing.AQueryAdded => $"{held}?x=1",
            Missing.ATrailingSlash => $"{held}/",
            Missing.TheSchemeInCapitals => $"NAGWAG{held["nagwag".Length..]}",
            Missing.AnotherDevice => new FrameAddress("door-camera").Write(kept),
            Missing.AGuessedId => _address.Write(FrameId.New()),
            Missing.PushedOut => PushedOutAddress(held),
            Missing.PastTenMinutes => PastTenMinutesAddress(held),
            _ => throw new ArgumentOutOfRangeException(nameof(missing))
        };
    }

    /// <summary>Twenty more pictures push the one held out; its address stays as it was.</summary>
    private string PushedOutAddress(string held)
    {
        for (var picture = 0; picture < 20; picture++)
            Keep();
        return held;
    }

    /// <summary>Ten minutes pass, and the picture held turns too old.</summary>
    private string PastTenMinutesAddress(string held)
    {
        _clock.Advance(TimeSpan.FromMinutes(10));
        return held;
    }

    /// <summary>Keeps a small picture, and gives its id.</summary>
    private FrameId Keep() => Keep([0xFF, 0xD8]);

    /// <summary>Keeps this picture, and gives its id.</summary>
    private FrameId Keep(byte[] jpeg)
    {
        var frame = new CameraFrame(jpeg, _clock.GetUtcNow(), PictureReading.NotSaid);
        Assert.That(_store.TryKeep(frame, Stamp, out var id), Is.True);
        return id;
    }

    /// <summary>A server with this test's frame resource, and a client connected to it.</summary>
    private Task<InMemoryMcp> ServedAsync() => InMemoryMcp.StartAsync([], [new FrameResource(_store, _address)]);

    /// <summary>What a read of this address was refused with.</summary>
    private static async Task<McpProtocolException> RefusalAsync(McpClient client, string uri)
    {
        try
        {
            await client.ReadResourceAsync(uri);
        }
        catch (McpProtocolException refused)
        {
            return refused;
        }

        Assert.Fail($"{uri} was read");
        throw new UnreachableException();
    }

    /// <summary>
    /// A resource on the same template that keeps every address it is asked about, and answers a blob.
    /// </summary>
    private sealed class RecordingResource : McpServerResource
    {
        private readonly List<string> _matched = [];
        private readonly List<string> _read = [];

        /// <summary>The addresses its match was asked about.</summary>
        public IReadOnlyList<string> Matched => _matched;

        /// <summary>The addresses its read was asked for.</summary>
        public IReadOnlyList<string> Read => _read;

        /// <inheritdoc />
        public override ResourceTemplate ProtocolResourceTemplate { get; } = new()
        {
            Name = "recorded",
            UriTemplate = "nagwag://camera/gate-camera/frames/{captureId}"
        };

        /// <inheritdoc />
        public override IReadOnlyList<object> Metadata { get; } = [];

        /// <inheritdoc />
        public override bool IsMatch(string uri)
        {
            _matched.Add(uri);
            return true;
        }

        /// <inheritdoc />
        public override ValueTask<ReadResourceResult> ReadAsync(
            RequestContext<ReadResourceRequestParams> request, CancellationToken cancellationToken)
        {
            var uri = request.Params!.Uri;
            _read.Add(uri);
            var blob = BlobResourceContents.FromBytes(new byte[] { 0xFF, 0xD8 }, uri, "image/jpeg");
            return ValueTask.FromResult(new ReadResourceResult { Contents = [blob] });
        }
    }

    /// <summary>A resource on the same template that matches no address, so the SDK itself answers not found.</summary>
    private sealed class NeverMatches : McpServerResource
    {
        /// <inheritdoc />
        public override ResourceTemplate ProtocolResourceTemplate { get; } = new()
        {
            Name = "never",
            UriTemplate = "nagwag://camera/gate-camera/frames/{captureId}"
        };

        /// <inheritdoc />
        public override IReadOnlyList<object> Metadata { get; } = [];

        /// <inheritdoc />
        public override bool IsMatch(string uri) => false;

        /// <inheritdoc />
        public override ValueTask<ReadResourceResult> ReadAsync(
            RequestContext<ReadResourceRequestParams> request, CancellationToken cancellationToken) =>
            throw new UnreachableException();
    }
}
