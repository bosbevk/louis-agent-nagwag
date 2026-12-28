using System.Threading.Channels;
using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Logging;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Failures;
using Nagwag.Packs.Watch.Photos.Showing;

namespace Nagwag.Packs.Watch.Movements;

/// <summary>
/// Opens one photo on the person's screen for a movement both sensors noticed, at most one a minute, with no AI asked.
/// Whatever goes wrong with one costs that photo alone.
/// </summary>
/// <remarks>
/// Producer and consumer, over a queue that holds one. The listening may never wait for a photo, or it would miss the
/// next movement, so it only leaves word here. One reader takes the photos, so two are never on their way at once.
/// </remarks>
internal sealed class EventPhotos : IAsyncDisposable
{
    private readonly Func<Func<CancellationToken, Task<bool>>, CancellationToken, Task<EyePhoto?>> _take;
    private readonly IPhotoScreen _screen;
    private readonly PhotoLock _hold;
    private readonly Action<PhotoUse> _tell;
    private readonly PhotoLog _log;
    private readonly EventPhotoLimits _limits;
    private readonly TimeProvider _clock;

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

    /// <summary>When a photo last reached the screen, by the steady clock; none while none has.</summary>
    private long? _openedAt;

    /// <summary>One that waits for movements already.</summary>
    private EventPhotos(Func<Func<CancellationToken, Task<bool>>, CancellationToken, Task<EyePhoto?>> take,
        IPhotoScreen screen, PhotoLock hold, Action<PhotoUse> tell, PhotoLog log, EventPhotoLimits limits,
        TimeProvider clock)
    {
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
    /// Takes one photo, within its time. It asks what it is handed right before the camera, and gives none when that
    /// says no.
    /// </param>
    /// <param name="screen">Where the person sees it.</param>
    /// <param name="hold">Looks at the Eye right before each photo.</param>
    /// <param name="tell">Gets each use of the camera, once it is known how it ended.</param>
    /// <param name="log">Where it says why the camera wasn't asked.</param>
    /// <param name="limits">How often one may open, and how long the end waits for one.</param>
    /// <param name="clock">The time, for the minute and for what is told.</param>
    public static EventPhotos Start(
        Func<Func<CancellationToken, Task<bool>>, CancellationToken, Task<EyePhoto?>> take, IPhotoScreen screen,
        PhotoLock hold, Action<PhotoUse> tell, PhotoLog log, EventPhotoLimits limits, TimeProvider clock) =>
        new(take, screen, hold, tell, log, limits, clock);

    /// <summary>Hears a notice, and never waits: a photo for it is taken beside whoever tells it.</summary>
    public void Hear(Notice notice)
    {
        DateTimeOffset? movementAt = notice switch
        {
            Notice.Movement { By: NoticingSensors.MotionSensor | NoticingSensors.Radar } both => both.At,
            Notice.Joined joined => joined.MovementAt,
            _ => null
        };
        if (movementAt is { } at) _due.Writer.TryWrite(new Due(at, _clock.GetTimestamp()));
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
    /// Whether a photo reached the screen too short a time before this movement was heard, or only after it was.
    /// </summary>
    private bool IsTooSoon(Due due) =>
        _openedAt is { } opened && _clock.GetElapsedTime(opened, due.HeardAt) < _limits.Between;

    /// <summary>Photographs a movement, and gives why the camera wasn't asked, if it wasn't.</summary>
    private async Task<PhotoHold?> TryPhotographAsync(Due due, CancellationToken stop)
    {
        try
        {
            var hold = await PhotographAsync(due, stop);
            if (hold is { } why) _log.Write(due.MovementAt, why);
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
    /// Looks at the Eye, takes one photo and hands it to the screen, each once. How it ended is told, unless the camera
    /// wasn't asked.
    /// </summary>
    private async Task<PhotoHold?> PhotographAsync(Due due, CancellationToken stop)
    {
        if (_screen.WhyNot() is not null) return PhotoHold.NoScreen;

        PhotoHold? hold = null;
        var wasAsked = false;
        EyePhoto? photo;
        try
        {
            photo = await _take(async ending =>
            {
                hold = await _hold.FindHoldAsync(ending);
                wasAsked = hold is null;
                return wasAsked;
            }, stop);
        }
        catch (PhotoFailedException failed)
        {
            // Its time can be over before anybody asked the camera, and then nothing was used.
            if (!wasAsked) return PhotoHold.NoTurn;

            Tell(due, failed.Why is PhotoFailure.Refused or PhotoFailure.CutOff
                ? PhotoEnd.Refused
                : PhotoEnd.DidntArrive);
            return null;
        }

        if (photo is null) return hold;

        Tell(due, await ShowAsync(photo, stop) ? PhotoEnd.Opened : PhotoEnd.CouldntOpen);
        return null;
    }

    /// <summary>Hands the photo to the screen, unless it was stopped, and gives whether that took it.</summary>
    private async Task<bool> ShowAsync(EyePhoto photo, CancellationToken stop)
    {
        stop.ThrowIfCancellationRequested();
        try
        {
            if (await _screen.ShowAsync(photo, stop) is not null) return false;
        }
        catch (Exception)
        {
            // A full disk, a viewer that breaks: whatever it was, the person has no photo.
            stop.ThrowIfCancellationRequested();
            return false;
        }

        _openedAt = _clock.GetTimestamp();
        return true;
    }

    /// <summary>Tells how a photo ended, now that it is known.</summary>
    private void Tell(Due due, PhotoEnd end) => _tell(new PhotoUse(due.MovementAt, end, _clock.GetUtcNow()));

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

    /// <summary>A movement a photo is due for: when it began, and when it was heard of by the steady clock.</summary>
    private sealed record Due(DateTimeOffset MovementAt, long HeardAt);
}
