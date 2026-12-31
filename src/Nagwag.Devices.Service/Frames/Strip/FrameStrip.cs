using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Service.Frames.Strip.Jpeg;
using Nagwag.Devices.Service.Frames.Strip.Words;
using Nagwag.Devices.Service.Messages.Strip;
using Nagwag.Devices.Service.Messages.Strip.Holes;

namespace Nagwag.Devices.Service.Frames.Strip;

/// <summary>
/// Puts the strip under a photo, one photo at a time. Whatever becomes of the strip, the photo comes, at most a set
/// time later, and says whether it has one. Without words, since nobody knows which time to tell, no photo gets one.
/// </summary>
public sealed class FrameStrip(
    IStripPainter painter,
    Func<DateTimeOffset, StripWords>? words,
    StripLimits limits,
    TimeProvider clock,
    ILogger<FrameStrip> logger)
{
    private readonly StripLog _log = new(logger);

    // Whose drawing it is. A turn that comes free goes to whoever waits for it before anybody else can take it.
    private readonly SemaphoreSlim _turn = new(1, 1);

    /// <summary>What starts a drawing, on a thread of its own unless told otherwise.</summary>
    internal TaskScheduler Scheduler { get; init; } = TaskScheduler.Default;

    /// <summary>The moment a call for a photo comes in, on the steady clock its strip's time is counted by.</summary>
    public long NoteCall() => clock.GetTimestamp();

    /// <summary>
    /// The photo with its strip, or just as it was when it is too large, its call has no time left, another is drawn
    /// for too long, or the drawing fails or takes too long. A call that ends first gets its cancellation and no photo.
    /// </summary>
    /// <param name="frame">The photo as the camera gave it.</param>
    /// <param name="calledAt">What <see cref="NoteCall"/> gave as the call came in.</param>
    /// <param name="token">Ends with the call.</param>
    public Task<FrameWithStrip> PutOnAsync(CameraFrame frame, long calledAt, CancellationToken token) =>
        PutOnAsync(frame, calledAt, mayWait: true, token);

    /// <summary>
    /// The same for a photo nobody waits for: while another is being drawn, or a caller waits for that, it comes back
    /// at once without a strip and may be tried again.
    /// </summary>
    public Task<FrameWithStrip> PutOnIfFreeAsync(CameraFrame frame, long calledAt, CancellationToken token) =>
        PutOnAsync(frame, calledAt, mayWait: false, token);

    /// <summary>The photo with its strip or as it was, whatever goes wrong, unless its call has ended.</summary>
    private async Task<FrameWithStrip> PutOnAsync(
        CameraFrame frame, long calledAt, bool mayWait, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        try
        {
            return await DrawInTimeAsync(frame, calledAt, mayWait, token).ConfigureAwait(false);
        }
        // Whatever went wrong around the drawing, such as a timer that can't be made, the photo itself is good. Only a
        // call that has ended gets none.
        catch (Exception failure)
        {
            token.ThrowIfCancellationRequested();
            TellFailure(failure);
            return new FrameWithStrip(frame, 0, 0);
        }
    }

    /// <summary>The photo with its strip, or as it was once its wait is over or it needs none.</summary>
    private async Task<FrameWithStrip> DrawInTimeAsync(
        CameraFrame frame, long calledAt, bool mayWait, CancellationToken token)
    {
        // Whoever found no words has told the log, so it isn't told again for each photo.
        if (words is null)
            return new FrameWithStrip(frame, 0, 0);
        if (frame.Jpeg.Length > limits.MostPhotoBytes)
            return WithoutStrip(frame, MissingFor(StripMessage.PhotoTooLarge));
        var askedAt = clock.GetTimestamp();
        if (limits.FindWaitAfter(clock.GetElapsedTime(calledAt, askedAt)) is not { } wait)
            return WithoutStrip(frame, MissingFor(StripMessage.NoTimeLeft));

        // Somebody else's photo has the turn, or a late drawing still does. That is no fault, so nothing is logged. A
        // caller waits for it no longer than leaves time enough for a drawing of its own.
        if (!await TryTakeTurnAsync(mayWait ? wait - limits.ShortestWait : TimeSpan.Zero, token).ConfigureAwait(false))
            return new FrameWithStrip(frame, 0, 0) { WasTurnTaken = true };

        var (drawing, stop) = StartDrawing(frame, words);
        try
        {
            // The wait for the turn counts, so the two together never hold the photo up for longer than one may.
            var left = wait - clock.GetElapsedTime(askedAt);
            var drawn = await drawing.WaitAsync(left > TimeSpan.Zero ? left : TimeSpan.Zero, clock, token)
                .ConfigureAwait(false);
            if (drawn.Missing is { } missing)
                return WithoutStrip(frame, missing);

            _log.TellPutOn();
            return drawn.Given;
        }
        catch (TimeoutException)
        {
            return WithoutStrip(frame, MissingFor(StripMessage.TooLate));
        }
        finally
        {
            // Whatever the painter does on hearing it runs elsewhere, so it can't hold the photo up. A drawing that has
            // ended hears nothing.
            _ = stop.CancelAsync();
        }
    }

    /// <summary>Takes the turn, waiting for it this long at most, and says whether it has it.</summary>
    private async Task<bool> TryTakeTurnAsync(TimeSpan atMost, CancellationToken token)
    {
        if (await _turn.WaitAsync(TimeSpan.Zero, CancellationToken.None).ConfigureAwait(false)) return true;
        if (atMost <= TimeSpan.Zero) return false;

        using var outOfTime = new CancellationTokenSource(atMost, clock);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(token, outOfTime.Token);
        try
        {
            await _turn.WaitAsync(either.Token).ConfigureAwait(false);
            return true;
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            return false;
        }
    }

    /// <summary>
    /// Starts the drawing on a thread of its own, with what tells it to stop. When it can't start, the turn goes
    /// straight back.
    /// </summary>
    private (Task<Drawn> Drawing, CancellationTokenSource Stop) StartDrawing(
        CameraFrame frame, Func<DateTimeOffset, StripWords> wordsFor)
    {
        // Such a thread keeps no program alive, and whoever waits for the drawing doesn't go on there.
        const TaskCreationOptions ownThread =
            TaskCreationOptions.LongRunning | TaskCreationOptions.RunContinuationsAsynchronously;
        try
        {
            // It has no timer and is tied to no other token, so there is nothing to let go. The drawing may still read
            // it long after its call has gone.
            var stop = new CancellationTokenSource();
            var drawing = Task.Factory.StartNew(
                () => Draw(frame, wordsFor, stop.Token), CancellationToken.None, ownThread, Scheduler);
            return (drawing, stop);
        }
        catch
        {
            _turn.Release();
            throw;
        }
    }

    /// <summary>Draws the strip, and gives the turn back once the painter has really ended.</summary>
    private Drawn Draw(CameraFrame frame, Func<DateTimeOffset, StripWords> wordsFor, CancellationToken stop)
    {
        try
        {
            var painted = painter.Paint(frame.Jpeg, wordsFor(frame.TakenAtUtc), stop);
            if (painted.Jpeg.Length > frame.Jpeg.Length + limits.MostMoreBytes)
                return new Drawn(new FrameWithStrip(frame, 0, 0), MissingFor(StripMessage.PictureTooLarge));

            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(painted.StripRows);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(painted.PhotoRows);
            var withStrip = frame.CopyWithJpeg(painted.Jpeg.Span);
            return new Drawn(new FrameWithStrip(withStrip, painted.StripRows, painted.PhotoRows), null);
        }
        catch (Exception failure)
        {
            return new Drawn(new FrameWithStrip(frame, 0, 0), MissingAfter(failure));
        }
        finally
        {
            _turn.Release();
        }
    }

    /// <summary>The photo as it was, once the log has been told why.</summary>
    private FrameWithStrip WithoutStrip(CameraFrame frame, MissingStrip missing)
    {
        _log.TellMissing(missing.Reason, missing.Line);
        return new FrameWithStrip(frame, 0, 0);
    }

    /// <summary>Tells the log of this failure, as far as that can be done.</summary>
    private void TellFailure(Exception failure)
    {
        try
        {
            var missing = MissingAfter(failure);
            _log.TellMissing(missing.Reason, missing.Line);
        }
        catch (Exception)
        {
            // A computer with no memory may have none for the words either. The photo matters more than its line.
        }
    }

    /// <summary>This reason, in its own words.</summary>
    private static MissingStrip MissingFor(StripMessage reason) => new(reason, MessageText.Template(reason));

    /// <summary>
    /// The reason for a drawing that failed. An error is told by its kind alone, since its words may tell of the
    /// picture.
    /// </summary>
    private static MissingStrip MissingAfter(Exception failure)
    {
        if (failure is UnknownPhotoException)
            return MissingFor(StripMessage.UnknownPhoto);

        var failed = new StripFailedHoles(failure.GetType().Name);
        return new MissingStrip(StripMessage.Failed, MessageText.Format(StripMessage.Failed, failed));
    }

    /// <summary>What a drawing came to: the photo with its strip, unless a reason says that it has none.</summary>
    private sealed record Drawn(FrameWithStrip Given, MissingStrip? Missing);

    /// <summary>Why a photo has no strip, and the line that tells it.</summary>
    private sealed record MissingStrip(StripMessage Reason, string Line);
}
