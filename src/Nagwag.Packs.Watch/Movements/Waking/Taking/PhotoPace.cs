using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Failures;

namespace Nagwag.Packs.Watch.Movements.Waking.Taking;

/// <summary>
/// Has the Eye take a photo every so often while a visit goes on, also while a model reads one or answers, and gives
/// each look the newest of them. With no such time set, each look takes its own.
/// </summary>
/// <remarks>
/// One photo is asked for at a time, and the next only once that is there or lost. As soon as one doesn't come this
/// stops and rests, and a look that comes before that is over has the same failure in place of an ask of its own, so
/// nothing goes round the Eye's no.
/// </remarks>
/// <param name="photographer">What takes the photos.</param>
/// <param name="photos">Where they are kept.</param>
/// <param name="limits">How often one is taken, and how long it may take.</param>
/// <param name="clock">The time.</param>
internal sealed class PhotoPace(EyePhotographer photographer, VisitPhotos photos, WakeLimits limits,
    TimeProvider clock)
{
    /// <summary>Held by whoever asks the camera.</summary>
    private readonly SemaphoreSlim _asking = new(1, 1);

    private Task _running = Task.CompletedTask;
    private Terms? _terms;

    /// <summary>Done as soon as the next photo is kept.</summary>
    private TaskCompletionSource _came = NewSign();

    /// <summary>When the camera was last asked, by the steady clock.</summary>
    private long _askedAt;

    /// <summary>Whether the camera gave a photo when last asked, so photos may come by themselves again.</summary>
    private bool _camera;

    /// <summary>When the photos last stopped coming by themselves.</summary>
    private long _stoppedAt;

    private volatile bool _rests;

    /// <summary>Why this stopped, whether the camera was asked, and when, until a look takes it.</summary>
    private Tuple<PhotoFailedException, bool, long>? _failed;

    /// <summary>The burst whose stills a look takes in place of an ask of its own; none while none runs.</summary>
    public BurstStills? Burst
    {
        get => Volatile.Read(ref field);
        set => Volatile.Write(ref field, value);
    }

    /// <summary>Whether a person set a time.</summary>
    public bool IsOn => limits.PhotoEvery > TimeSpan.Zero;

    /// <summary>A turn begins, whose photo is followed by others for as long as these allow it.</summary>
    /// <param name="guard">Makes what says whether the camera may be asked, for each photo.</param>
    /// <param name="goesOn">Whether another photo is wanted.</param>
    /// <param name="stops">What ends it: quiet, and the end of the chat.</param>
    public void Begin(Func<PhotoAttempt> guard, Func<bool> goesOn, params CancellationToken[] stops) =>
        (_terms, _rests) = (new Terms(guard, goesOn, stops), false);

    /// <summary>
    /// The photo for a turn's own look: the newest that no model read, or else the next one, which something that moved
    /// doesn't wait for. None when the camera may not be asked.
    /// </summary>
    /// <param name="guard">What says whether it may be asked, and what moved that the photo has to show.</param>
    /// <param name="stop">The stop of the look.</param>
    public async Task<EyePhoto?> TakeForALookAsync(PhotoAttempt guard, CancellationToken stop)
    {
        // A burst has the camera already, so one of its stills is this look's.
        if (Burst is { } burst && await burst.TakeNextAsync(guard.MovedAt, stop) is { } still) return still;
        if (!IsOn) return await AskAsync(guard, stop);

        while (true)
        {
            if (FindNewest() is { } ready) return ready;
            // While photos come by themselves the next one is this look's, unless it has to be of now.
            if (guard.MovedAt is null && await WaitForNextAsync(stop) is { } next) return next;

            ThrowWhatFailed(guard);
            if (guard.MovedAt is null && UntilNext() is var wait && wait > TimeSpan.Zero)
            {
                await Task.Delay(wait, clock, stop);
                continue;
            }

            await _asking.WaitAsync(stop);
            try
            {
                // The one that was on its way may be here by now, or lost.
                if (FindNewest() is { } came) return came;

                ThrowWhatFailed(guard);
                var askedAt = clock.GetUtcNow();
                if (await AskAsync(guard, stop) is not { } photo) return null;

                photos.Add(photo, askedAt);
                _camera = true;
                return photo;
            }
            finally
            {
                _asking.Release();
            }
        }

        EyePhoto? FindNewest() => photos.TakeNewest(limits.PhotoEvery, guard.MovedAt);
    }

    /// <summary>
    /// The newest photo that no model read, or else the next. None once no more come, since this never asks for one.
    /// </summary>
    public async Task<EyePhoto?> WaitForNextAsync(CancellationToken stop)
    {
        while (true)
        {
            // Before the look at what is there, so none that comes right after it is missed.
            var (came, running) = (Volatile.Read(ref _came), _running);
            var hasEnded = running.IsCompleted;
            if (photos.TakeNewest(limits.PhotoEvery, movedAt: null) is { } newest) return newest;
            if (hasEnded) return null;

            await Task.WhenAny(running, came.Task).WaitAsync(stop);
        }
    }

    /// <summary>
    /// A turn's look has this photo, and others follow it from now on when it came straight from the camera. One that
    /// the first word had taken is one of the visit too, and counts from now.
    /// </summary>
    public void NoteTaken(EyePhoto photo)
    {
        Burst?.NoteLooked(photo);
        if (photos.Add(photo, clock.GetUtcNow()))
        {
            Volatile.Write(ref _askedAt, clock.GetTimestamp());
            _camera = true;
        }

        if (!IsOn || !_camera || !_running.IsCompleted || _terms is not { } terms) return;

        Run(terms);
    }

    /// <summary>
    /// Has photos come again in the same turn once they stopped: as soon as its terms allow it, but after one that
    /// didn't come only when the camera had its rest. Whether they come.
    /// </summary>
    public bool TryGoOn()
    {
        if (!_running.IsCompleted) return true;
        if (!IsOn || _rests || _terms is not { } terms || !terms.GoesOn()) return false;
        if (!_camera && clock.GetElapsedTime(Volatile.Read(ref _stoppedAt)) < WakeLimits.AfterAFailure) return false;

        Run(terms);
        return true;
    }

    /// <summary>No photo is wanted until a turn begins, since nothing may read one. A running burst ends.</summary>
    public void Rest()
    {
        Pause();
        Burst?.Stop(PacketEnd.NoMoney);
    }

    /// <summary>No photo comes by itself until a turn begins, since the looks pause too.</summary>
    public void Pause() => _rests = true;

    private void Run(Terms terms)
    {
        (_camera, _failed) = (false, null);
        _running = Task.Run(() => RunAsync(terms), CancellationToken.None);
    }

    private async Task RunAsync(Terms terms)
    {
        try
        {
            using var either = CancellationTokenSource.CreateLinkedTokenSource(terms.Stops);
            while (true)
            {
                if (UntilNext() is var wait && wait > TimeSpan.Zero) await Task.Delay(wait, clock, either.Token);
                if (_rests || !terms.GoesOn())
                {
                    // Nothing is wrong with the camera, so the next look has them come again.
                    _camera = true;
                    return;
                }

                if (!await TakeOneAsync(terms.Guard(), either.Token)) return;
            }
        }
        catch (Exception)
        {
            // It was ended, or something else broke. The next look asks for a photo itself.
        }
        finally
        {
            Volatile.Write(ref _stoppedAt, clock.GetTimestamp());
        }
    }

    /// <summary>Takes the next photo, unless a look did just now. False when none came.</summary>
    private async Task<bool> TakeOneAsync(PhotoAttempt guard, CancellationToken stop)
    {
        await _asking.WaitAsync(stop);
        try
        {
            if (UntilNext() > TimeSpan.Zero) return true;

            var askedAt = clock.GetUtcNow();
            if (await AskAsync(guard, stop) is not { } photo) return false;

            stop.ThrowIfCancellationRequested();
            photos.Add(photo, askedAt);
            Interlocked.Exchange(ref _came, NewSign()).TrySetResult();
            return true;
        }
        catch (PhotoFailedException failure)
        {
            // Noted before the camera is free again, so a look that waits for it finds this and doesn't ask.
            Volatile.Write(ref _failed, Tuple.Create(failure, guard.WasAsked, clock.GetTimestamp()));
            return false;
        }
        finally
        {
            _asking.Release();
        }
    }

    /// <summary>
    /// A failure a moment ago is the look's own. An older one says nothing of now, so the camera is asked again.
    /// </summary>
    private void ThrowWhatFailed(PhotoAttempt guard)
    {
        if (Interlocked.Exchange(ref _failed, null) is not var (failure, wasAsked, at)) return;
        if (clock.GetElapsedTime(at) >= WakeLimits.AfterAFailure) return;

        if (wasAsked) guard.NoteAsked();
        throw new PhotoFailedException(failure.Why, failure.Said, failure.Code);
    }

    /// <summary>How long until the next photo is due.</summary>
    private TimeSpan UntilNext() => limits.PhotoEvery - clock.GetElapsedTime(Volatile.Read(ref _askedAt));

    private Task<EyePhoto?> AskAsync(PhotoAttempt guard, CancellationToken stop)
    {
        Volatile.Write(ref _askedAt, clock.GetTimestamp());
        return photographer.TakeByItselfAsync(limits.Photo.UntilAsked, limits.Photo.Try, guard, stop);
    }

    private static TaskCompletionSource NewSign() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>What a turn allows.</summary>
    private sealed record Terms(Func<PhotoAttempt> Guard, Func<bool> GoesOn, CancellationToken[] Stops);
}
