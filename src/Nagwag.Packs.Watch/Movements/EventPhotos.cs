using System.Threading.Channels;
using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Logging;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Failures;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;

namespace Nagwag.Packs.Watch.Movements;

/// <summary>
/// Opens one photo on the person's screen for an event of the Eye that both sensors noticed, at most one a minute, with
/// no AI asked. Whatever goes wrong with one costs that photo alone.
/// </summary>
/// <remarks>
/// Producer and consumer, over a queue that holds one. The listening may never wait for a photo, or it would miss the
/// next movement, so it only leaves word here. One reader takes the photos, so two are never on their way at once.
/// </remarks>
internal sealed class EventPhotos : IAsyncDisposable
{
    private readonly Func<IAskGuard, CancellationToken, Task<EyePhoto?>> _take;
    private readonly IPhotoScreen _screen;
    private readonly PhotoLock _hold;
    private readonly Action<PhotoUse> _tell;
    private readonly PhotoLog _log;
    private readonly EventPhotoLimits _limits;
    private readonly TimeProvider _clock;
    private readonly NewestPhoto? _newest;
    private readonly Action<EyePhoto>? _came;

    /// <summary>The movement whose photo comes next. One that comes while another waits gets no photo.</summary>
    private readonly Channel<Due> _due = Channel.CreateBounded<Due>(
        new BoundedChannelOptions(capacity: 1)
        {
            FullMode = BoundedChannelFullMode.DropWrite,
            SingleReader = true
        });

    private readonly CancellationTokenSource _stop = new();
    private readonly TaskCompletionSource _anotherEye = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Task _taking;

    /// <summary>
    /// When the last photo ended that the camera was asked for, by the steady clock; none while it never was.
    /// </summary>
    private long? _endedAt;

    /// <summary>
    /// How often quiet was asked for or lifted. Odd while it is quiet, and a movement heard at another count than now
    /// was heard before the person last changed it.
    /// </summary>
    private int _quietChanges;

    /// <summary>One that waits for movements already.</summary>
    private EventPhotos(Func<IAskGuard, CancellationToken, Task<EyePhoto?>> take, IPhotoScreen screen, PhotoLock hold,
        Action<PhotoUse> tell, PhotoLog log, EventPhotoLimits limits, TimeProvider clock, NewestPhoto? newest,
        Action<EyePhoto>? came)
    {
        (_newest, _came) = (newest, came);
        _take = take;
        _screen = screen;
        _hold = hold;
        _tell = tell;
        _log = log;
        _limits = limits;
        _clock = clock;
        // On a thread of its own, so a viewer that blocks it blocks nobody else.
        _taking = Task.Run(() => TakeEachAsync(_stop.Token), CancellationToken.None);
    }

    /// <summary>Done once another Eye answers than the one the chat opened with. No photo opens after that.</summary>
    public Task AnotherEye => _anotherEye.Task;

    /// <summary>Whether a movement still waits for its photo to be looked at.</summary>
    public bool HasOneWaiting => _due.Reader.Count > 0;

    /// <summary>Starts waiting for movements.</summary>
    /// <param name="take">
    /// Takes one photo, within its time. It asks the guard it is handed right before each ask of the camera, and gives
    /// none when that says no to the first.
    /// </param>
    /// <param name="screen">Where the person sees it.</param>
    /// <param name="hold">Looks at the Eye right before each ask.</param>
    /// <param name="tell">Gets each use of the camera, once it is known how it ended.</param>
    /// <param name="log">Where it says why the camera wasn't asked.</param>
    /// <param name="limits">How often one may open, how long to look for its event, and how long the end waits.</param>
    /// <param name="clock">The time, for the minute, the looking and what is told.</param>
    /// <param name="newest">Where a photo that opened is noted, for a person who asks to see it again.</param>
    /// <param name="came">Gets each photo that came in before quiet, for the person finder. It never waits.</param>
    public static EventPhotos Start(Func<IAskGuard, CancellationToken, Task<EyePhoto?>> take, IPhotoScreen screen,
        PhotoLock hold, Action<PhotoUse> tell, PhotoLog log, EventPhotoLimits limits, TimeProvider clock,
        NewestPhoto? newest = null, Action<EyePhoto>? came = null) =>
        new(take, screen, hold, tell, log, limits, clock, newest, came);

    /// <summary>Hears a notice, and never waits: a photo for it is taken beside whoever tells it.</summary>
    public void Hear(Notice notice)
    {
        DateTimeOffset? movementAt = notice switch
        {
            Notice.Movement { By: NoticingSensors.MotionSensor | NoticingSensors.Radar } both => both.At,
            Notice.Joined joined => joined.MovementAt,
            _ => null
        };
        var changes = Volatile.Read(ref _quietChanges);
        if (movementAt is { } at && !IsQuiet(changes))
            _due.Writer.TryWrite(new Due(at, _clock.GetTimestamp(), changes));
    }

    /// <summary>
    /// While it is quiet no photo opens. One on its way isn't broken off, or the camera would still be at it when a
    /// person asks for theirs, but it is never shown.
    /// </summary>
    public void SetQuiet(bool quiet)
    {
        var changes = Volatile.Read(ref _quietChanges);
        if (IsQuiet(changes) != quiet) Interlocked.CompareExchange(ref _quietChanges, changes + 1, changes);
    }

    /// <summary>
    /// Ends it, and with it a photo on its way: nothing opens afterwards. One that hangs is left behind once the end
    /// had its time.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        await Task.WhenAny(_taking, Task.Delay(_limits.End));
    }

    /// <summary>Takes a photo for each movement whose turn comes, until it is stopped or another Eye answers.</summary>
    private async Task TakeEachAsync(CancellationToken stop)
    {
        try
        {
            await foreach (var due in _due.Reader.ReadAllAsync(stop))
            {
                if (IsTooSoon(due) || await TryPhotographAsync(due, stop) is not PhotoHold.AnotherEye) continue;

                _anotherEye.SetResult();
                return;
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            // It was let go, which is how it ends.
        }
    }

    /// <summary>
    /// Whether the last photo ended too short a time before this movement was heard, or only after it was.
    /// </summary>
    private bool IsTooSoon(Due due) =>
        _endedAt is { } ended && _clock.GetElapsedTime(ended, due.HeardAt) < _limits.Between;

    /// <summary>Photographs a movement, and gives what the Eye said against it, if anything.</summary>
    private async Task<PhotoHold?> TryPhotographAsync(Due due, CancellationToken stop)
    {
        try
        {
            var hold = await PhotographAsync(due, stop);
            // Another Eye ends the photos whether or not a full disk still takes the line that says so.
            if (hold is { } why) Guard(() => _log.Write(due.MovementAt, why));
            return hold;
        }
        catch (Exception fault)
        {
            stop.ThrowIfCancellationRequested();
            Guard(() => _log.WriteFault(due.MovementAt, fault));
            return null;
        }
    }

    /// <summary>
    /// Tries for a photo until the Eye has opened an event for this movement, or has had its time to. Gives what the
    /// last look said against it, if anything.
    /// </summary>
    private async Task<PhotoHold?> PhotographAsync(Due due, CancellationToken stop)
    {
        if (_screen.WhyNot() is not null) return PhotoHold.NoScreen;

        while (true)
        {
            if (WasHushed(due)) return PhotoHold.Quiet;

            var hold = await TakeOneAsync(due, stop);
            // Time brings an event, and nothing else that was missing.
            if (hold is not (PhotoHold.NoEvent or PhotoHold.UsedEvent)) return hold;

            var left = _limits.LookFor - _clock.GetElapsedTime(due.HeardAt);
            if (left <= TimeSpan.Zero) return hold;

            // Nobody has the camera's turn meanwhile, so a photo a person asks for never waits for this.
            await Task.Delay(left < _limits.LookEvery ? left : _limits.LookEvery, _clock, stop);
        }
    }

    /// <summary>
    /// Has one turn at the camera, and hands the photo to the screen. How it ended is told, unless the camera wasn't
    /// asked.
    /// </summary>
    private async Task<PhotoHold?> TakeOneAsync(Due due, CancellationToken stop)
    {
        var attempt = new PhotoAttempt(_hold, () => WasHushed(due));
        PhotoEnd end;
        try
        {
            if (await _take(attempt, stop) is not { } photo) return attempt.Hold;
            if (WasHushed(due)) return PhotoHold.Quiet;

            _came?.Invoke(photo);
            end = await ShowAsync(photo, stop);
        }
        catch (PhotoFailedException failed)
        {
            // Quiet came while it waited to ask again, so nobody hears of the answer it had.
            if (attempt.Hold is PhotoHold.Quiet) return PhotoHold.Quiet;
            if (!attempt.WasAsked) return HoldOf(failed.Why);

            end = EndOf(failed.Why);
        }
        finally
        {
            // Before it is told, which may fail too: a camera that was asked rests for the minute whatever came.
            if (attempt.WasAsked) _endedAt = _clock.GetTimestamp();
        }

        _tell(new PhotoUse(due.MovementAt, end, attempt.Tries, _clock.GetUtcNow()));
        // The look before a second try may have found another Eye, which ends the photos as a first look does.
        return attempt.Hold is PhotoHold.AnotherEye ? attempt.Hold : null;
    }

    /// <summary>Hands the photo to the screen, unless it was stopped, and gives whether that took it.</summary>
    private async Task<PhotoEnd> ShowAsync(EyePhoto photo, CancellationToken stop)
    {
        stop.ThrowIfCancellationRequested();
        try
        {
            if (await _screen.ShowAsync(photo, stop) is not null) return PhotoEnd.CouldntOpen;

            var opened = new OfferedPhoto(photo);
            _newest?.Note(opened);
            return PhotoEnd.Opened;
        }
        catch (Exception)
        {
            // A full disk, a viewer that breaks: whatever it was, the person has no photo.
            stop.ThrowIfCancellationRequested();
            return PhotoEnd.CouldntOpen;
        }
    }

    /// <summary>Why the camera was never asked, when it failed before that.</summary>
    private static PhotoHold HoldOf(PhotoFailure why) =>
        why is PhotoFailure.TimedOut or PhotoFailure.CameraBusy ? PhotoHold.NoTurn : PhotoHold.EyeLost;

    /// <summary>How a photo ended that failed once the camera was asked.</summary>
    private static PhotoEnd EndOf(PhotoFailure why) => why switch
    {
        PhotoFailure.Refused or PhotoFailure.CameraBusy => PhotoEnd.Refused,
        PhotoFailure.CutOff => PhotoEnd.CutOff,
        _ => PhotoEnd.DidntArrive
    };

    /// <summary>Writes something. What can't be written, as on a full disk, is lost alone.</summary>
    private static void Guard(Action write)
    {
        try
        {
            write();
        }
        catch (Exception)
        {
            // The log is the only one to tell, and just couldn't be told.
        }
    }

    /// <summary>Whether it is quiet after this many changes.</summary>
    private static bool IsQuiet(int changes) => changes % 2 != 0;

    /// <summary>Whether quiet was asked for since this movement was heard, even if it was lifted again.</summary>
    private bool WasHushed(Due due) => due.QuietChanges != Volatile.Read(ref _quietChanges);

    /// <summary>
    /// A movement a photo is due for: when it began, when it was heard of by the steady clock, and how often quiet had
    /// changed by then.
    /// </summary>
    private sealed record Due(DateTimeOffset MovementAt, long HeardAt, int QuietChanges);
}
