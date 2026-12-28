using System.Diagnostics.CodeAnalysis;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Service.Frames;

/// <summary>
/// Keeps the camera's latest pictures in memory, within the limits, so a caller can read one by its id. A picture
/// leaves when newer ones need its room, one asked for with settings of its own before any other, or when it turns too
/// old, even if nothing else is asked all night.
/// </summary>
/// <remarks>
/// A bounded, time-limited cache that drops the oldest first. .NET's MemoryCache was not used: at its size limit it
/// refuses the new entry, and it compacts the least recently used first, where here the newest is always kept and
/// the oldest goes. Dropping a picture lets the garbage collector free its bytes later; they are not wiped.
/// </remarks>
public sealed class FrameStore : IReportsHealth, IDisposable
{
    private readonly Lock _gate = new();
    private readonly FrameLimits _limits;
    private readonly TimeProvider _clock;
    private readonly ITimer _timer;
    private readonly List<Held> _oldestFirst = [];
    private readonly Dictionary<FrameId, Held> _byId = [];
    private long _totalBytes;

    /// <summary>A store that keeps pictures within these limits, aging them on this clock.</summary>
    public FrameStore(FrameLimits limits, TimeProvider clock)
    {
        _limits = limits;
        _clock = clock;
        _timer = clock.CreateTimer(static store => ((FrameStore)store!).LetGoOfTheOld(), this,
            Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    /// <summary>The most the store keeps, and for how long.</summary>
    public FrameLimits Limits => _limits;

    /// <summary>How many pictures are held now.</summary>
    public int Count
    {
        get
        {
            lock (_gate)
                return _oldestFirst.Count;
        }
    }

    /// <summary>The bytes of every picture held now, added up.</summary>
    public long TotalBytes
    {
        get
        {
            lock (_gate)
                return _totalBytes;
        }
    }

    /// <summary>
    /// Keeps a picture under a new id, pushing out the oldest until it fits. A picture larger than all the room there
    /// is, on its own, is refused, and nothing held is pushed out for it.
    /// </summary>
    public bool TryKeep(CameraFrame frame, FrameStamp stamp, out FrameId id)
    {
        id = default;
        long size = frame.Jpeg.Length;
        if (size > _limits.MaxBytes)
            return false;

        // The id's random bits are drawn before the lock, so the lock holds only the store's own work.
        var newId = FrameId.New();
        lock (_gate)
        {
            var now = _clock.GetUtcNow();
            DropTheExpired(now);
            while (_oldestFirst.Count >= _limits.MaxFrames || _totalBytes + size > _limits.MaxBytes)
                MakeRoom();

            var held = new Held(newId, frame, stamp, now + _limits.MaxAge);
            _oldestFirst.Add(held);
            _byId.Add(newId, held);
            _totalBytes += size;
            ArmForTheOldest(now);
        }

        id = newId;
        return true;
    }

    /// <summary>
    /// Finds a picture while it is held and younger than its age limit. Reading it doesn't remove it.
    /// </summary>
    public bool TryFind(FrameId id, [MaybeNullWhen(false)] out CameraFrame frame)
    {
        frame = TryFindHeld(id, out var held) ? held.Frame : null;
        return frame is not null;
    }

    /// <summary>The stamp a picture was kept with, while it is held and younger than its age limit.</summary>
    public bool TryFindStamp(FrameId id, [MaybeNullWhen(false)] out FrameStamp stamp)
    {
        stamp = TryFindHeld(id, out var held) ? held.Stamp : null;
        return stamp is not null;
    }

    /// <summary>Stops the timer; the pictures go with the store.</summary>
    public void Dispose() => _timer.Dispose();

    /// <summary>The store is in the service's own memory, so it works for as long as the service runs.</summary>
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PartHealth>>([PartHealth.Ok(DevicePart.FrameStore)]);

    /// <summary>The picture held under this id with its stamp, while it is younger than its age limit.</summary>
    private bool TryFindHeld(FrameId id, [MaybeNullWhen(false)] out Held held)
    {
        lock (_gate)
        {
            // Too old is gone, even in the instant before the timer comes to drop it.
            var now = _clock.GetUtcNow();
            if (_byId.TryGetValue(id, out held) && !held.IsExpiredAt(now))
                return true;

            held = null;
            return false;
        }
    }

    /// <summary>The timer's work: drops every picture that has turned too old, and waits for the next.</summary>
    private void LetGoOfTheOld()
    {
        lock (_gate)
        {
            var now = _clock.GetUtcNow();
            DropTheExpired(now);
            ArmForTheOldest(now);
        }
    }

    /// <summary>Drops the oldest pictures for as long as they are too old.</summary>
    private void DropTheExpired(DateTimeOffset now)
    {
        while (_oldestFirst is [var oldest, ..] && oldest.IsExpiredAt(now))
            DropAt(0);
    }

    /// <summary>
    /// Drops the oldest picture that had settings of its own, or the oldest of all when none of those is left. So a
    /// caller who asks for many of them can't push out a movement's photo that nobody has fetched yet.
    /// </summary>
    private void MakeRoom() => DropAt(Math.Max(0, _oldestFirst.FindIndex(held => held.Stamp.IsAdjusted)));

    /// <summary>Drops the picture at this place, counted from the oldest.</summary>
    private void DropAt(int place)
    {
        var dropped = _oldestFirst[place];
        _oldestFirst.RemoveAt(place);
        _byId.Remove(dropped.Id);
        _totalBytes -= dropped.Size;
    }

    /// <summary>
    /// Sets the timer for the moment the oldest picture turns too old, or turns it off when none is held.
    /// </summary>
    private void ArmForTheOldest(DateTimeOffset now)
    {
        var dueIn = _oldestFirst is [var oldest, ..]
            ? oldest.ExpiresAtUtc - now
            : Timeout.InfiniteTimeSpan;
        _timer.Change(dueIn, Timeout.InfiniteTimeSpan);
    }

    /// <summary>A picture held, with its id, its stamp and the moment it turns too old to keep.</summary>
    private sealed record Held(FrameId Id, CameraFrame Frame, FrameStamp Stamp, DateTimeOffset ExpiresAtUtc)
    {
        /// <summary>The picture's bytes, counted against the store's total.</summary>
        public long Size => Frame.Jpeg.Length;

        /// <summary>Whether the picture has turned too old by this moment, the moment itself included.</summary>
        public bool IsExpiredAt(DateTimeOffset now) => now >= ExpiresAtUtc;
    }
}
