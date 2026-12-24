using LouisAgent.Choices;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Packs.Watch.Connection;
using Nagwag.Packs.Watch.Photos.Failures;

namespace Nagwag.Packs.Watch.Photos;

/// <summary>
/// Takes one new picture with the Eye at this address and fetches that same one. It never tries again by itself.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
public sealed class EyePhotographer(Uri? address, PhotoLimits limits)
{
    /// <summary>
    /// The photo of what the camera faces now. When there is none, a <see cref="PhotoFailedException"/> says why, but
    /// whoever stops it themselves gets their own cancellation back.
    /// </summary>
    public async Task<EyePhoto> TakeAsync(CancellationToken cancellationToken)
    {
        // One time for all of it, the opening too, and the caller's own stop ends it sooner.
        using var ending = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        ending.CancelAfter(limits.Time);
        try
        {
            return await TakeAndFetchAsync(ending.Token);
        }
        // Looked at first, since the time may be up by now as well.
        catch (Exception) when (cancellationToken.IsCancellationRequested)
        {
            throw new OperationCanceledException(cancellationToken);
        }
        catch (PhotoFailedException)
        {
            throw;
        }
        // What went wrong isn't kept underneath, since its words may be the Eye's.
        catch (Exception failure)
        {
            throw new PhotoFailedException(WhyOf(failure));
        }
    }

    /// <summary>Has the Eye take one picture, and fetches it over the same connection.</summary>
    private async Task<EyePhoto> TakeAndFetchAsync(CancellationToken ending)
    {
        // With no address there is no Eye to ask.
        if (address is null) throw new PhotoFailedException(PhotoFailure.EyeLost);

        await using var eye = await EyeConnection.OpenAsync(address, limits.ReplyBytes, limits.Time, ending);
        var answer = await eye.Client.CallToolAsync(DeviceTool.CameraCaptureFrame.Wire(), cancellationToken: ending);
        var taken = TakenPicture.Of(answer, limits);
        return taken.ReadPhoto(await FetchAsync(eye.Client, taken, ending));
    }

    /// <summary>What the Eye gives for the picture it just took, or a failure when it no longer has it.</summary>
    private static async Task<ReadResourceResult> FetchAsync(McpClient eye, TakenPicture taken,
        CancellationToken ending)
    {
        try
        {
            return await eye.ReadResourceAsync(taken.Address, cancellationToken: ending);
        }
        // The protocol's versions have two codes for an address nothing is at, and the Eye answers with the agreed one:
        // an Eye that is slow to open is talked to in an earlier version, with the first of them.
        catch (McpProtocolException missing)
            when (missing.ErrorCode is McpErrorCode.ResourceNotFound or McpErrorCode.InvalidParams)
        {
            throw new PhotoFailedException(PhotoFailure.Gone);
        }
    }

    /// <summary>Why there is no photo, by the kind of error alone.</summary>
    private static PhotoFailure WhyOf(Exception failure) => failure switch
    {
        // The caller's own stop never gets here, so only the time ends anything.
        OperationCanceledException => PhotoFailure.TimedOut,
        HttpRequestException { HttpRequestError: HttpRequestError.ConfigurationLimitExceeded } => PhotoFailure.TooBig,
        _ => PhotoFailure.EyeLost
    };
}
