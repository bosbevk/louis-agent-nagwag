using LouisAgent.Choices;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Gate;

namespace Nagwag.Devices.Service.Frames;

/// <summary>
/// Serves the camera's pictures through MCP's resources/read, at the address a picture's link gave. Any other
/// address, or a picture no longer held, is answered not found, exactly as the SDK answers an address nothing serves.
/// </summary>
/// <remarks>
/// Our own resource, not the SDK's template matching: an address is one only when it reads back to itself through
/// the device's own address, so no unescaping or loose match can reach a picture.
/// </remarks>
public sealed class FrameResource(FrameStore store, FrameAddress address) : McpServerResource
{
    /// <summary>What every picture is.</summary>
    public const string MimeType = "image/jpeg";

    /// <inheritdoc />
    public override ResourceTemplate ProtocolResourceTemplate { get; } = new()
    {
        Name = DeviceResource.CameraFrame.Wire(),
        Title = "camera.frame",
        UriTemplate = address.Template,
        MimeType = MimeType,
        Description = "A picture the camera took, as a camera_capture_frame or camera_capture_adjusted link gave it."
    };

    /// <inheritdoc />
    public override IReadOnlyList<object> Metadata { get; } = [];

    /// <summary>Whether this is one of this device's picture addresses, as written; the store isn't asked.</summary>
    public override bool IsMatch(string uri) => address.TryRead(uri, out _);

    /// <summary>The picture at this address as one JPEG blob, or not found when the store no longer holds it.</summary>
    public override ValueTask<ReadResourceResult> ReadAsync(
        RequestContext<ReadResourceRequestParams> request, CancellationToken cancellationToken)
    {
        var uri = request.Params.Uri;
        if (!address.TryRead(uri, out var id) || !store.TryFind(id, out var frame))
            throw ResourceNotFound.For(uri, request.Server.NegotiatedProtocolVersion);

        var blob = BlobResourceContents.FromBytes(frame.Jpeg, uri, MimeType);
        return ValueTask.FromResult(new ReadResourceResult { Contents = [blob] });
    }
}
