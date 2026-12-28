using LouisAgent.Choices;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Packs.Watch.Connection;
using Nagwag.Packs.Watch.Photos.Failures;

namespace Nagwag.Packs.Watch.Photos.Asking;

/// <summary>The real connection to an Eye, over which its picture tool is called and its picture read.</summary>
internal sealed class EyePhotoLine : IPhotoLine
{
    private readonly EyeConnection _eye;

    /// <summary>Over a connection that is open, which it closes when it is let go.</summary>
    private EyePhotoLine(EyeConnection eye) => _eye = eye;

    /// <summary>Reaches the Eye at this address. With no address there is no Eye to ask, so it is lost.</summary>
    public static async Task<IPhotoLine> OpenAsync(Uri? address, PhotoLimits limits, CancellationToken ending)
    {
        if (address is null) throw new PhotoFailedException(PhotoFailure.EyeLost);

        return new EyePhotoLine(await EyeConnection.OpenAsync(address, limits.ReplyBytes, limits.Time, ending));
    }

    /// <inheritdoc />
    public Task<CallToolResult> AskAsync(CancellationToken ending) =>
        _eye.Client.CallToolAsync(DeviceTool.CameraCaptureFrame.Wire(), cancellationToken: ending).AsTask();

    /// <inheritdoc />
    public async Task<ReadResourceResult> FetchAsync(string address, CancellationToken ending)
    {
        try
        {
            return await _eye.Client.ReadResourceAsync(address, cancellationToken: ending);
        }
        // The protocol's versions have two codes for an address nothing is at, and the Eye answers with the agreed one:
        // an Eye that is slow to open is talked to in an earlier version, with the first of them.
        catch (McpProtocolException missing)
            when (missing.ErrorCode is McpErrorCode.ResourceNotFound or McpErrorCode.InvalidParams)
        {
            throw new PhotoFailedException(PhotoFailure.Gone);
        }
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => _eye.DisposeAsync();
}
