using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;

/// <summary>
/// The newest still of one burst, for an ordinary look to take instead of asking the camera itself. Whoever has no use
/// for the burst any more stops it here.
/// </summary>
/// <param name="first">The ordinary look's still that the burst follows, which no later look gets again.</param>
/// <param name="clock">The steady time.</param>
/// <param name="quiet">Quiet that is asked for from now on, after which no look gets a still of it.</param>
internal sealed class BurstStills(EyePhoto first, TimeProvider clock, CancellationToken quiet = default)
{
    /// <summary>
    /// How old a still may be, from when it was asked for, to show a look how it is now. A look waits no longer for
    /// one.
    /// </summary>
    public static TimeSpan LongestAge { get; } = TimeSpan.FromSeconds(1.5);

    private readonly Lock _gate = new();
    private readonly CancellationTokenSource _stopped = new();

    /// <summary>The camera's number of the still the last look had.</summary>
    private long _looked = first.CaptureSequence;

    /// <summary>The newest still, when it was asked for, and the same by the steady clock.</summary>
    private (EyePhoto Photo, DateTimeOffset AskedAt, long Since)? _newest;

    /// <summary>Done at the next still, or once no more come.</summary>
    private TaskCompletionSource _changed = NewSign();

    private bool _come;
    private int _why = -1;

    /// <summary>Cancelled once somebody outside the burst has stopped it.</summary>
    public CancellationToken Stopped => _stopped.Token;

    /// <summary>Why somebody outside the burst stopped it; none while nobody did.</summary>
    public PacketEnd? StoppedFor => Volatile.Read(ref _why) is >= 0 and var why ? (PacketEnd)why : null;

    /// <summary>The camera is asked for stills from now on, so a look may wait for one.</summary>
    public void Begin()
    {
        lock (_gate) _come = true;
    }

    /// <summary>The burst has this still.</summary>
    /// <param name="photo">The still.</param>
    /// <param name="askedAt">When it was asked for at the earliest, by this computer's clock.</param>
    public void Add(EyePhoto photo, DateTimeOffset askedAt)
    {
        lock (_gate)
        {
            // The person's clock may be set back or forward, so an age is by the steady one.
            _newest = (photo, askedAt, photo.AskedAt ?? clock.GetTimestamp());
            Signal();
        }
    }

    /// <summary>No more stills come, so whoever waits for one asks the camera itself.</summary>
    public void End()
    {
        lock (_gate)
        {
            _come = false;
            Signal();
        }
    }

    /// <summary>Ends the whole burst, for this reason. It never waits for that.</summary>
    public void Stop(PacketEnd why)
    {
        Interlocked.CompareExchange(ref _why, (int)why, -1);
        End();
        _ = _stopped.CancelAsync();
    }

    /// <summary>A look had this photo, wherever it came from, so no later look gets an older one.</summary>
    public void NoteLooked(EyePhoto photo)
    {
        lock (_gate) _looked = Math.Max(_looked, photo.CaptureSequence);
    }

    /// <summary>
    /// The newest still that no look had yet, or else the next one. None while the burst takes no stills, or when no
    /// fresh one comes in time.
    /// </summary>
    /// <param name="movedAt">When something moved that it has to show; none when any will do.</param>
    /// <param name="stop">The stop of the look.</param>
    public async Task<EyePhoto?> TakeNextAsync(DateTimeOffset? movedAt, CancellationToken stop)
    {
        using var late = new CancellationTokenSource(LongestAge, clock);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(stop, late.Token);
        try
        {
            while (true)
            {
                var (still, next) = Find(movedAt);
                if (next is null) return still;

                await next.WaitAsync(either.Token);
            }
        }
        catch (OperationCanceledException) when (!stop.IsCancellationRequested)
        {
            // The burst's camera is slow or hangs, so the look goes its own bounded way.
            return null;
        }
    }

    /// <summary>The still that will do, or what to wait for; neither when no more come.</summary>
    private (EyePhoto? Still, Task? Next) Find(DateTimeOffset? movedAt)
    {
        lock (_gate)
        {
            if (!_come || quiet.IsCancellationRequested) return (null, null);
            if (_newest is not var (photo, askedAt, since) || photo.CaptureSequence <= _looked ||
                askedAt <= movedAt || clock.GetElapsedTime(since) > LongestAge)
                return (null, _changed.Task);

            _looked = photo.CaptureSequence;
            return (photo, null);
        }
    }

    /// <summary>Wakes whoever waits. Only a holder of the gate calls it.</summary>
    private void Signal()
    {
        _changed.TrySetResult();
        _changed = NewSign();
    }

    private static TaskCompletionSource NewSign() => new(TaskCreationOptions.RunContinuationsAsynchronously);
}
