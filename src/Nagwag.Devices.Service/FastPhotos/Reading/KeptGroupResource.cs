using System.Text.Json;
using LouisAgent.Choices;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Kept;
using Nagwag.Devices.Contract.Kept.Reading;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Kept;

namespace Nagwag.Devices.Service.FastPhotos.Reading;

/// <summary>
/// Serves a watch's photos through MCP's resources/read, a few at a time: first the facts of the group as JSON, then
/// one JPEG for each photo in the same order. Reading removes nothing, so a lost answer is simply asked for again.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class KeptGroupResource(
    KeptPictures kept, KeptLimits limits, KeptAddress address, AnswerTurn answers) : McpServerResource
{
    /// <summary>What the first of the contents is.</summary>
    public const string FactsMimeType = "application/json";

    /// <summary>
    /// The most the photos of one answer weigh together. One photo alone is always given, whatever it weighs.
    /// </summary>
    public const int MostBytes = 4 * 1024 * 1024;

    /// <inheritdoc />
    public override ResourceTemplate ProtocolResourceTemplate { get; } = new()
    {
        Name = DeviceResource.CameraWatchPhotos.Wire(),
        Title = "camera.watch_photos",
        UriTemplate = address.Template,
        Description = """
            The photos the camera took for a watch, a few at a time: first their facts as JSON, then the photos
            themselves in the same order. Ask on after the number in readUpTo.
            """
    };

    /// <inheritdoc />
    public override IReadOnlyList<object> Metadata { get; } = [];

    /// <summary>Whether this is one of this device's watch addresses, as written; the photos aren't asked.</summary>
    public override bool IsMatch(string uri) => address.TryRead(uri, out _);

    /// <summary>The group after the number in this address, once the answer before it is gone.</summary>
    public override async ValueTask<ReadResourceResult> ReadAsync(
        RequestContext<ReadResourceRequestParams> request, CancellationToken cancellationToken)
    {
        var uri = request.Params.Uri;
        if (!address.TryRead(uri, out var after))
            throw ResourceNotFound.For(uri, request.Server.NegotiatedProtocolVersion);

        return await answers.WriteAsync(
            () => new ReadResourceResult { Contents = WriteOut(ReadWithinTheWeight(after), uri) }, cancellationToken);
    }

    /// <summary>
    /// The group after this number, with as many photos as one answer may weigh. A shorter one is read anew, so the
    /// number it reads up to is never past a photo that was left out.
    /// </summary>
    private KeptGroup ReadWithinTheWeight(KeptNumber? after)
    {
        var most = limits.MostInOneRead;
        var group = kept.ReadAfter(after, most);
        while (most > 1 && group.Pictures.Sum(one => (long)one.Picture.Frame.Jpeg.Length) > MostBytes)
            group = kept.ReadAfter(after, --most);

        return group;
    }

    /// <summary>The facts as JSON, and then each photo under the name its facts give it.</summary>
    private List<ResourceContents> WriteOut(KeptGroup group, string uri)
    {
        var reply = new KeptGroupReply(group.Start, [.. group.Pictures.Select(one => one.Facts)], group.Gaps,
            group.ReadUpTo, group.FirstHeld);
        var facts = new TextResourceContents
        {
            Uri = uri,
            MimeType = FactsMimeType,
            Text = JsonSerializer.Serialize(reply, WatchWire.Options)
        };
        return
        [
            facts,
            .. group.Pictures.Select(one => BlobResourceContents.FromBytes(
                one.Picture.Frame.Jpeg, address.WriteNameOf(one.Facts.Number), FrameResource.MimeType))
        ];
    }
}
