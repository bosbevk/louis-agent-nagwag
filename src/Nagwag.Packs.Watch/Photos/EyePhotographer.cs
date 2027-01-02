using LouisAgent.Abstractions.Logging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Packs.Watch.Messages.PhotoLog;
using Nagwag.Packs.Watch.Messages.PhotoLog.Holes;
using Nagwag.Packs.Watch.Photos.Asking;
using Nagwag.Packs.Watch.Photos.Failures;
using Nagwag.Packs.Watch.Photos.Losing;
using Nagwag.Packs.Watch.Photos.Streaming;
using Nagwag.Packs.Watch.Photos.Streaming.Reading;

namespace Nagwag.Packs.Watch.Photos;

/// <summary>
/// Takes one new picture with an Eye and fetches that same one, one ask of the camera at a time. When it was too soon,
/// the camera was busy or the Eye's state changed, it waits a little and asks again, within small limits.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
public sealed class EyePhotographer
{
    private readonly Func<CancellationToken, Task<IPhotoLine>> _open;
    private readonly PhotoLimits _limits;
    private readonly TimeProvider _clock;
    private readonly CameraTurn _turn;
    private long _captureSequence;

    /// <summary>One for the Eye at this address, or for none.</summary>
    public EyePhotographer(Uri? address, PhotoLimits limits)
        : this(ending => EyePhotoLine.OpenAsync(address, limits, ending), limits, TimeProvider.System) =>
        Stream = new StreamSource(
            ending => EyeWatchLine.OpenAsync(address, limits, new WatchLog(Log), ending), NumberNext);

    /// <summary>One that reaches its Eye in this way, on this clock.</summary>
    internal EyePhotographer(Func<CancellationToken, Task<IPhotoLine>> open, PhotoLimits limits, TimeProvider clock)
    {
        _open = open;
        _limits = limits;
        _clock = clock;
        _turn = new CameraTurn(limits, clock);
    }

    /// <summary>Where the Eye's words of a refused photo go, and why it holds no camera open for a watch.</summary>
    internal ILogger Log { get; set; } = NullLogger.Instance;

    /// <summary>
    /// Where the same Eye's photos of every half second come from; none where a test reaches its Eye another way.
    /// </summary>
    internal StreamSource? Stream { get; }

    /// <summary>The place of the next photo of this Eye among all that are asked for or read here.</summary>
    internal long NumberNext() => Interlocked.Increment(ref _captureSequence);

    /// <summary>Gets each photo a person asked for, as soon as it is here. It must be quick and never throw.</summary>
    internal Action<EyePhoto>? WhenAskedFor { get; set; }

    /// <summary>Asked as each photo of the watch begins, for what takes that one in.</summary>
    internal Func<IPhotoStore>? FindStore { get; set; }

    /// <summary>
    /// The photo of what the camera faces now. When there is none, a <see cref="PhotoFailedException"/> says why, but
    /// whoever stops it themselves gets their own cancellation back.
    /// </summary>
    public async Task<EyePhoto> TakeAsync(CancellationToken cancellationToken)
    {
        var times = new PhotoTimes(_limits.TurnWait, _limits.Time, BeginsWithTheTurn: true);
        _turn.NotePerson();
        try
        {
            // Only a guard can say no, and here is none.
            var photo = (await TakeAsync(times, guard: null, cancellationToken))!;
            WhenAskedFor?.Invoke(photo);
            return photo;
        }
        finally
        {
            _turn.NoteDone();
        }
    }

    /// <summary>
    /// The photo of what the camera faces now, for something that happened and not for a person who asks. There is none
    /// when its guard says no to the first ask.
    /// </summary>
    /// <param name="untilAsked">How long the turn, the guard's look and the opening may take before each ask.</param>
    /// <param name="attempt">How long one ask and its fetch may take together.</param>
    /// <param name="guard">Asked right before each ask, while nobody else has the camera.</param>
    /// <param name="cancellationToken">Whoever stops it gets their own cancellation back.</param>
    /// <param name="mayRetry">Whether a refusal that may pass is asked again after a little.</param>
    /// <param name="isOfTheWatch">Whether it is a watch's, which stores its photos.</param>
    internal async Task<EyePhoto?> TakeByItselfAsync(TimeSpan untilAsked, TimeSpan attempt, IAskGuard guard,
        CancellationToken cancellationToken, bool mayRetry = true, bool isOfTheWatch = true)
    {
        var times = new PhotoTimes(untilAsked, attempt, BeginsWithTheTurn: false, MayRetry: mayRetry);
        var store = isOfTheWatch ? FindStore?.Invoke() : null;
        var asks = new CountedAsks(guard);
        try
        {
            var photo = await TakeAsync(times, asks, cancellationToken);
            if (photo is not null && store is not null) await store.StoreAsync(photo, cancellationToken);
            return photo;
        }
        catch (PhotoFailedException failure)
        {
            if (asks.FindLoss(failure.Why) is { } why) store?.NoteLost(why);
            throw;
        }
    }

    /// <summary>Asks until there is a photo or an answer that stands. While it waits, others have the turn.</summary>
    private async Task<EyePhoto?> TakeAsync(PhotoTimes times, IAskGuard? guard, CancellationToken stop)
    {
        var again = new AskingAgain(_clock);
        CallToolResult? before = null;
        try
        {
            while (true)
            {
                var asked = await AskOnceAsync(times, guard, again, before, stop);
                if (asked.Wait is not { } wait) return asked.Photo;

                before = asked.Answer;
                await Task.Delay(wait, _clock, stop);
            }
        }
        // Looked at first, since the time may be up by now as well.
        catch (Exception) when (stop.IsCancellationRequested)
        {
            throw new OperationCanceledException(stop);
        }
        catch (PhotoFailedException refused)
        {
            NoteSaid(refused);
            throw;
        }
        // What went wrong isn't kept underneath, since its words may be the Eye's.
        catch (Exception failure)
        {
            throw new PhotoFailedException(WhyOf(failure));
        }
    }

    /// <summary>
    /// One try, over a connection of its own: the turn, the look, one ask, and the fetch once the turn is free again.
    /// </summary>
    /// <param name="times">How long it may take.</param>
    /// <param name="guard">Has a say before the ask; none for a photo a person asks for.</param>
    /// <param name="again">Says whether the answer stands.</param>
    /// <param name="before">What the Eye answered to the ask before this one, if there was one.</param>
    /// <param name="stop">Whoever wanted it stopped.</param>
    private async Task<Asked> AskOnceAsync(PhotoTimes times, IAskGuard? guard, AskingAgain again,
        CallToolResult? before, CancellationToken stop)
    {
        using var time = new CancellationTokenSource(times.Waiting, _clock);
        using var ending = CancellationTokenSource.CreateLinkedTokenSource(stop, time.Token);
        using var turn = await FindTurnAsync(guard, before, ending.Token, stop);
        if (turn is null) return before is null ? Asked.Nothing : throw TakenPicture.FailureOf(before, _limits);
        if (times.BeginsWithTheTurn) time.CancelAfter(times.Try);
        var opening = _open(ending.Token);
        Task<CallToolResult>? asking = null;
        try
        {
            var line = await opening.WaitAsync(ending.Token);
            if (!times.BeginsWithTheTurn) time.CancelAfter(times.Try);
            // A call that is already over never reaches the Eye, so it may not count as an ask.
            ending.Token.ThrowIfCancellationRequested();
            guard?.NoteAsked();
            // The next ask can start before this JPEG is fetched or read.
            var sequence = NumberNext();
            var askedAt = _clock.GetTimestamp();
            asking = turn.AskAsync(during =>
            {
                // Only once it has gone out, so what the guard asks for then comes behind it.
                var sent = line.AskAsync(during);
                guard?.NoteUnderWay();
                return sent;
            });
            var answer = await asking.WaitAsync(ending.Token);

            if (AskingAgain.TookNoStill(answer)) guard?.NoteNoStill();
            if (times.MayRetry && again.WaitAfter(answer) is { } wait) return new Asked(null, answer, wait);

            var taken = TakenPicture.Of(answer, _limits);
            var photo = taken.ReadPhoto(await line.FetchAsync(taken.Address, ending.Token));
            var whole = photo with
            {
                CaptureSequence = sequence,
                AskedAt = askedAt,
                CameAt = _clock.GetTimestamp()
            };
            return new Asked(whole, answer, Wait: null);
        }
        finally
        {
            // Nobody waits for it: the ask may go on for a while after its caller has left.
            _ = CloseAsync(opening, asking);
        }
    }

    /// <summary>
    /// The camera's turn with a yes to asking it now. None when the guard says no, or when an earlier answer stands
    /// because the look, or the turn after a cut-off, doesn't come. Any other turn that doesn't come is a busy camera.
    /// </summary>
    private async Task<HeldTurn?> FindTurnAsync(IAskGuard? guard, CallToolResult? before, CancellationToken ending,
        CancellationToken stop)
    {
        // A cut-off stays true however long ago it was, but the seconds of one that came too soon are over by now.
        var wasCutOff = before is not null && TakenPicture.CodeOf(before) is ToolRefusal.StateChanged;
        HeldTurn? turn = null;
        var mayAsk = false;
        try
        {
            // Only a photo by itself has a guard, and it waits behind the people.
            turn = await (guard is null ? _turn.TakeAsync(ending) : _turn.TakeBehindPeopleAsync(ending));
            mayAsk = guard is null || await guard.MayAskAsync(ending).WaitAsync(ending);
            return mayAsk ? turn : null;
        }
        catch (OperationCanceledException) when (!wasCutOff && turn is null && !stop.IsCancellationRequested)
        {
            throw new PhotoFailedException(PhotoFailure.CameraBusy);
        }
        catch (Exception) when (before is not null && !stop.IsCancellationRequested)
        {
            return null;
        }
        finally
        {
            if (!mayAsk) turn?.Dispose();
        }
    }

    /// <summary>Closes the connection once nothing is asked over it any more, also one that opens too late.</summary>
    private static async Task CloseAsync(Task<IPhotoLine> opening, Task<CallToolResult>? asking)
    {
        try
        {
            if (asking is not null) await asking;
        }
        catch (Exception)
        {
            // Whoever still waited for it has heard why.
        }

        try
        {
            await using var line = await opening;
        }
        catch (Exception)
        {
            // It never opened, or broke as it closed, and there is nobody left to tell.
        }
    }

    /// <summary>Keeps in the log what the Eye said of a photo it refused, which nobody else reads.</summary>
    private void NoteSaid(PhotoFailedException refused)
    {
        if (refused.Said is not { } said) return;

        var words = new EyeSaidHoles(said);
        Log.Log(LogLevel.Information, PhotoLogMessage.EyeSaid, words);
    }

    /// <summary>Why there is no photo, by the kind of error alone.</summary>
    private static PhotoFailure WhyOf(Exception failure) => failure switch
    {
        // The caller's own stop never gets here, so only a time that is over ends anything.
        OperationCanceledException or TimeoutException => PhotoFailure.TimedOut,
        HttpRequestException { HttpRequestError: HttpRequestError.ConfigurationLimitExceeded } => PhotoFailure.TooBig,
        _ => PhotoFailure.EyeLost
    };

    /// <summary>What came of one ask: a photo, or what the Eye answered and how long to wait before the next.</summary>
    private sealed record Asked(EyePhoto? Photo, CallToolResult? Answer, TimeSpan? Wait)
    {
        /// <summary>The guard said no, so nothing was asked and nothing will be.</summary>
        public static Asked Nothing { get; } = new(null, null, null);
    }
}
