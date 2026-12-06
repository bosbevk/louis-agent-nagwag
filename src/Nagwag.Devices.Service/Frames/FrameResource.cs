using LouisAgent.Abstractions.Messages;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Service.Messages;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.Messages.Camera.Holes;

namespace Nagwag.Devices.Service.Frames;

/// <summary>
/// Serves the camera's pictures through MCP's resources/read, at the address a picture's link gave. Any other
/// address, or a picture no longer held, is answered not found, exactly as the SDK answers an address nothing serves.
/// </summary>
/// <remarks>
/// Our own resource, not the SDK's template matching: an address is one only when it reads back to itself through
/// the device's own address, so no unescaping or loose match can reach a picture.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public sealed class FrameResource(FrameStore store, FrameAddress address) : McpServerResource
{
    /// <summary>What every picture is.</summary>
    public const string MimeType = "image/jpeg";

    /// <summary>
    /// The first protocol version whose not-found is the invalid-parameters code; earlier ones have their own.
    /// </summary>
    private const string InvalidParamsSince = "2026-07-28";

    /// <inheritdoc />
    public override ResourceTemplate ProtocolResourceTemplate { get; } = new()
    {
        Name = "camera_frame",
        Title = "camera.frame",
        UriTemplate = address.Template,
        MimeType = MimeType,
        Description = "A picture the camera took, as a camera_capture_frame link gave it."
    };

    /// <inheritdoc />
    public override IReadOnlyList<object> Metadata { get; } = [];

    /// <summary>Whether this is one of this device's picture addresses, as written; the store isn't asked.</summary>
    public override bool IsMatch(string uri) => address.TryRead(uri, out _);

    /// <summary>The picture at this address as one JPEG blob, or not found when the store no longer holds it.</summary>
    public override ValueTask<ReadResourceResult> ReadAsync(
        RequestContext<ReadResourceRequestParams> request, CancellationToken cancellationToken)
    {
        var uri = request.Params?.Uri ?? string.Empty;
        if (!address.TryRead(uri, out var id) || !store.TryFind(id, out var frame))
            throw NotFound(uri, request.Server.NegotiatedProtocolVersion);

        var blob = BlobResourceContents.FromBytes(frame.Jpeg, uri, MimeType);
        return ValueTask.FromResult(new ReadResourceResult { Contents = [blob] });
    }

    /// <summary>
    /// The SDK's own not-found for this address: its words, and the code of the protocol version the client agreed.
    /// </summary>
    private static McpProtocolException NotFound(string uri, string? agreedVersion)
    {
        var missing = new FrameNotFoundHoles(uri);
        var message = MessageText.Format(CameraToolMessage.FrameNotFound, missing);
        var code = string.CompareOrdinal(agreedVersion, InvalidParamsSince) >= 0
            ? McpErrorCode.InvalidParams
            : McpErrorCode.ResourceNotFound;
        return new McpProtocolException(message, code);
    }
}
