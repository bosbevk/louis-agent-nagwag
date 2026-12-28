using LouisAgent.Choices;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Packs.Watch.Connection;
using Nagwag.Packs.Watch.Photos.Failures;

namespace Nagwag.Packs.Watch.Photos;

/// <summary>
/// Takes one new picture with the Eye at this address and fetches that same one, one photo at a time. One that was cut
/// off because the Eye's state changed is asked for once more, and nothing else is ever tried again.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
public sealed class EyePhotographer(Uri? address, PhotoLimits limits)
{
    private readonly SemaphoreSlim _turn = new(1, 1);

    /// <summary>How many photos a person asked for wait for their turn or have it.</summary>
    private int _asked;

    /// <summary>
    /// The photo of what the camera faces now. When there is none, a <see cref="PhotoFailedException"/> says why, but
    /// whoever stops it themselves gets their own cancellation back.
    /// </summary>
    public async Task<EyePhoto> TakeAsync(CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _asked);
        try
        {
            return await InTurnAsync(limits.Time, _turn.WaitAsync, ending => TakeAndFetchAsync(guard: null, ending),
                cancellationToken);
        }
        finally
        {
            Interlocked.Decrement(ref _asked);
        }
    }

    /// <summary>
    /// The photo of what the camera faces now, for something that happened and not for a person who asks. It has this
    /// time in place of theirs, both tries together, and there is none when its guard says no to the first. It lets
    /// every photo a person asked for go first.
    /// </summary>
    /// <param name="time">How long it may take in all, waiting for its turn and the guard's looks too.</param>
    /// <param name="letGo">How long the Eye has to let its camera go when that time was over.</param>
    /// <param name="guard">Asked right before each try, while nobody else has the camera.</param>
    /// <param name="cancellationToken">Whoever stops it gets their own cancellation back.</param>
    internal Task<EyePhoto?> TakeByItselfAsync(TimeSpan time, TimeSpan letGo, IAskGuard guard,
        CancellationToken cancellationToken) =>
        InTurnAsync<EyePhoto?>(time, WaitBehindAskedAsync, async ending =>
        {
            if (!await guard.MayAskAsync(ending)) return null;
            try
            {
                return await TakeAndFetchAsync(guard, ending);
            }
            // An Eye that answered, if only to say no, has let its camera go already.
            catch (Exception failure) when (failure is not PhotoFailedException && ending.IsCancellationRequested)
            {
                // The Eye hears only now that nobody waits for it, and refuses whoever asks while its camera is still
                // at it. That would be the person, whose own photo stands behind this one.
                await Task.Delay(letGo, cancellationToken);
                throw;
            }
        }, cancellationToken);

    /// <summary>Waits for the turn, and passes it on for as long as a person's own photo waits for one.</summary>
    private async Task WaitBehindAskedAsync(CancellationToken ending)
    {
        await _turn.WaitAsync(ending);
        while (Volatile.Read(ref _asked) > 0)
        {
            // Whoever waits already gets it before this one, which stands behind them from here on.
            _turn.Release();
            await Task.Yield();
            await _turn.WaitAsync(ending);
        }
    }

    /// <summary>
    /// Does this once nobody else is at the camera, since the Eye takes one picture at a time. When it doesn't come to
    /// an end in time, or goes wrong, a <see cref="PhotoFailedException"/> says why.
    /// </summary>
    /// <param name="time">How long it may take in all.</param>
    /// <param name="waitForTurn">Comes back with the turn, or fails without it.</param>
    /// <param name="take">What to do in it.</param>
    /// <param name="cancellationToken">Whoever stops it gets their own cancellation back.</param>
    private async Task<TPhoto> InTurnAsync<TPhoto>(TimeSpan time, Func<CancellationToken, Task> waitForTurn,
        Func<CancellationToken, Task<TPhoto>> take, CancellationToken cancellationToken)
    {
        // One time for all of it, the wait for its turn and the opening too, and the caller's own stop ends it sooner.
        using var ending = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        ending.CancelAfter(time);
        var hasTurn = false;
        try
        {
            await waitForTurn(ending.Token);
            hasTurn = true;
            return await take(ending.Token);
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
        finally
        {
            if (hasTurn) _turn.Release();
        }
    }

    /// <summary>Has the Eye take one picture, and fetches it over the same connection.</summary>
    /// <param name="guard">Has a say before each ask; none for a photo a person asks for.</param>
    /// <param name="ending">When its time is over, or whoever wanted it stopped.</param>
    private async Task<EyePhoto> TakeAndFetchAsync(IAskGuard? guard, CancellationToken ending)
    {
        // With no address there is no Eye to ask.
        if (address is null) throw new PhotoFailedException(PhotoFailure.EyeLost);

        await using var eye = await EyeConnection.OpenAsync(address, limits.ReplyBytes, limits.Time, ending);
        var answer = await AskAsync(eye.Client, guard, ending);
        // The Eye let the first one in and then left the state it was in, as it does when it wakes. Whatever comes of
        // the second ask is the answer, a second cut-off too.
        if (TakenPicture.WasCutOff(answer) && await MayAskAgainAsync(guard, ending))
            answer = await AskAsync(eye.Client, guard, ending);

        var taken = TakenPicture.Of(answer, limits);
        return taken.ReadPhoto(await FetchAsync(eye.Client, taken, ending));
    }

    /// <summary>Asks the Eye to take a picture, once.</summary>
    private static ValueTask<CallToolResult> AskAsync(McpClient eye, IAskGuard? guard, CancellationToken ending)
    {
        // A call that is already over never reaches the Eye, so it may not count as an ask.
        ending.ThrowIfCancellationRequested();
        guard?.NoteAsked();
        return eye.CallToolAsync(DeviceTool.CameraCaptureFrame.Wire(), cancellationToken: ending);
    }

    /// <summary>
    /// Whether a photo that was cut off may be asked for once more. With no answer from the guard it may not, and then
    /// it stays the photo that was cut off.
    /// </summary>
    private static async Task<bool> MayAskAgainAsync(IAskGuard? guard, CancellationToken ending)
    {
        if (guard is null) return true;
        try
        {
            return await guard.MayAskAsync(ending);
        }
        catch (Exception)
        {
            // Its time was over, or the look broke. Whoever stopped it themselves still gets their own stop back.
            return false;
        }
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
