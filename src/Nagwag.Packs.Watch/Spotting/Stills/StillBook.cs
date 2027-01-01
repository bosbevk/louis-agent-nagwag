using System.Runtime.CompilerServices;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Stills.Fixed;
using Nagwag.Packs.Watch.Spotting.Tracks;

namespace Nagwag.Packs.Watch.Spotting.Stills;

/// <summary>
/// Has the spotter look at each photo once, whoever asks for it, and keeps the answer with that photo for as long as
/// anybody else keeps the photo. Whoever asks sees to it that photos may be looked at now.
/// </summary>
/// <param name="spotter">What looks. It is somebody else's to let go.</param>
/// <param name="tracker">Follows people and animals from still to still.</param>
/// <param name="clock">The steady clock that looks are timed by; the computer's own when left out.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
internal sealed class StillBook(ISpotter spotter, LocalTracker tracker, TimeProvider? clock = null)
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    /// <summary>Held for each change of what is kept, and while the tracker follows, one at a time.</summary>
    private readonly Lock _gate = new();

    /// <summary>One photo at a time is looked at, in the order they were asked for.</summary>
    private readonly SemaphoreSlim _turn = new(1, 1);

    /// <summary>
    /// The look at each photo, by the photo's identity. It keeps no photo in memory, and lets an answer go with the
    /// last copy of its photo, so one that waits long to be read still has its own.
    /// </summary>
    private readonly ConditionalWeakTable<object, Task<StillFinds>> _looks = [];

    /// <summary>How many wait for each of those looks now, apart from the row.</summary>
    private readonly ConditionalWeakTable<object, StrongBox<int>> _waiters = [];

    /// <summary>The most photos whose boxes are kept, which is a minute and a half at two a second.</summary>
    private const int MostKept = 180;

    /// <summary>What was found in this visit's photos, in the order they were looked at.</summary>
    private readonly List<(DateTimeOffset At, StillFinds Finds)> _found = [];

    /// <summary>The newest photo of this visit with somebody in it.</summary>
    public NewestSomebody Somebody { get; } = new();

    /// <summary>The newest photo of this visit, while a vehicle is in it.</summary>
    public NewestVehicle Vehicle { get; } = new();

    /// <summary>The last photos of this visit with anything in them.</summary>
    public ShownPhotos Shown { get; } = new();

    /// <summary>No visit, for a photo that says nothing of who is there now.</summary>
    public const int NoVisit = -1;

    private int _visit;

    /// <summary>Tells the latest look of the row that somebody waits for another one.</summary>
    private CancellationTokenSource _way = new();

    /// <summary>Hears each time a photo was looked at, from whichever thread that was on. It never waits.</summary>
    public Action? Looked { get; set; }

    /// <summary>
    /// What knows the animals that are part of the view, from visit to visit; none where each one counts.
    /// </summary>
    public FixedAnimals? FixedAnimals { get; init; }

    /// <summary>A new visit begins, and nobody of the one before is followed into it.</summary>
    public void BeginVisit()
    {
        lock (_gate)
        {
            _visit++;
            _found.Clear();
            Somebody.Clear();
            Vehicle.Clear();
            Shown.Clear();
            tracker.Clear();
        }

        spotter.Forget();
    }

    /// <summary>
    /// What is found on this photo. A spotter that can't look says so in the answer; only the caller's own stop throws.
    /// </summary>
    public Task<StillFinds> LookAsync(EyePhoto photo, CancellationToken stop) =>
        WaitAsync(photo, () => LookAsync(photo, null, stop));

    /// <summary>Counts whoever waits for a look at this photo, for as long as they do.</summary>
    private async Task<T> WaitAsync<T>(EyePhoto photo, Func<Task<T>> wait)
    {
        var waiters = _waiters.GetValue(photo.Identity, static _ => new StrongBox<int>());
        Interlocked.Increment(ref waiters.Value);
        try
        {
            return await wait();
        }
        finally
        {
            Interlocked.Decrement(ref waiters.Value);
        }
    }

    /// <summary>
    /// A photo has come and will be looked at, maybe only after newer ones. Gives the visit it belongs to.
    /// </summary>
    public int Expect(EyePhoto photo)
    {
        lock (_gate)
        {
            Somebody.Expect(photo);
            return _visit;
        }
    }

    /// <summary>
    /// The same for a photo that waited, which says nothing of any visit but its own. It may take longer, and is looked
    /// at anew when the spotter couldn't before.
    /// </summary>
    public Task<StillFinds> LookForTheRowAsync(EyePhoto photo, int visit)
    {
        if (FindDone(photo) is { HasLooked: false }) _looks.Remove(photo.Identity);
        return LookAsync(photo, visit, CancellationToken.None);
    }

    private async Task<StillFinds> LookAsync(EyePhoto photo, int? visit, CancellationToken stop)
    {
        while (true)
        {
            stop.ThrowIfCancellationRequested();
            try
            {
                return await FindOrStart(photo, visit, stop).WaitAsync(stop);
            }
            catch (OperationCanceledException) when (!stop.IsCancellationRequested)
            {
                // Another one asked first and was called off before the photo was looked at, so it is asked anew.
            }
        }
    }

    /// <summary>What was found on the last photos of this visit, each with when it was taken.</summary>
    public IReadOnlyList<(DateTimeOffset At, StillFinds Finds)> ListFound()
    {
        lock (_gate) return [.. _found];
    }

    /// <summary>What was found on this photo, when that is known by now.</summary>
    public StillFinds? FindDone(EyePhoto photo)
    {
        lock (_gate)
        {
            var isKnown = _looks.TryGetValue(photo.Identity, out var look);
            return isKnown && look!.IsCompletedSuccessfully ? look.Result : null;
        }
    }

    /// <summary>What was found on this photo within this time; none when that isn't known by then.</summary>
    /// <param name="photo">The photo.</param>
    /// <param name="longest">The longest it is waited for. The look itself goes on.</param>
    /// <param name="clock">The time.</param>
    /// <param name="stop">What calls the look off.</param>
    public Task<StillFinds?> LookWithinAsync(EyePhoto photo, TimeSpan longest, TimeProvider clock,
        CancellationToken stop) => WaitAsync(photo, async () =>
    {
        var look = LookAsync(photo, null, stop);
        try
        {
            return await look.WaitAsync(longest, clock, stop);
        }
        catch (TimeoutException)
        {
            return null;
        }
    });

    /// <summary>The look at this photo that runs or is over, or a new one.</summary>
    private Task<StillFinds> FindOrStart(EyePhoto photo, int? itsVisit, CancellationToken stop)
    {
        lock (_gate)
        {
            var isKnown = _looks.TryGetValue(photo.Identity, out var known) && !known.IsCanceled;
            // Somebody waits for this one, and a look of the row may be before it or be the same.
            if (itsVisit is null && known is not { IsCompleted: true }) _ = _way.CancelAsync();
            if (isKnown) return known!;

            var visit = itsVisit ?? _visit;
            if (itsVisit is not null) _way = new CancellationTokenSource();
            CancellationToken? way = itsVisit is null ? null : _way.Token;
            // It joins the row here. The pool may start two looks the other way round, and then the later photo would
            // go first.
            var turn = _turn.WaitAsync(stop);
            var started = Task.Run(() => SpotAsync(photo, visit, way, turn, stop), CancellationToken.None);
            _looks.AddOrUpdate(photo.Identity, started);
            return started;
        }
    }

    /// <summary>Waits for its turn, and has the spotter look unless it was called off by then.</summary>
    private async Task<StillFinds> SpotAsync(EyePhoto photo, int visit, CancellationToken? way, Task turn,
        CancellationToken stop)
    {
        await turn;
        try
        {
            stop.ThrowIfCancellationRequested();
            var began = _clock.GetTimestamp();
            var asked = new PhotoToSpot(photo.CaptureSequence, photo.ToPictureToRead(), photo.TakenAt)
            { GivesWay = way, Begins = () => began = _clock.GetTimestamp() };
            var all = await AskAsync(asked, stop);
            var answer = FixedAnimals?.TakeOut(all, photo) ?? all;
            var time = new LookTime(began, _clock.GetElapsedTime(began));
            var finds = Note(answer, photo, visit) with { Time = time };
            Looked?.Invoke();
            return finds;
        }
        finally
        {
            _turn.Release();
        }
    }

    /// <summary>The spotter's answer, also when it broke, since that costs the watch nothing but this look.</summary>
    private async Task<SpotterAnswer> AskAsync(PhotoToSpot photo, CancellationToken stop)
    {
        try
        {
            return await spotter.LookAsync(photo, stop);
        }
        catch (Exception fault) when (!stop.IsCancellationRequested)
        {
            return new NotSpotted(photo.Number, photo.TakenAt, SpotterFailure.Failed, fault);
        }
    }

    /// <summary>Has the tracker follow this answer, unless it is of a visit that is over.</summary>
    private StillFinds Note(SpotterAnswer answer, EyePhoto photo, int visit)
    {
        var isOnlyTheRows = !_waiters.TryGetValue(photo.Identity, out var waiters) ||
                            Volatile.Read(ref waiters.Value) == 0;
        lock (_gate)
        {
            if (visit != _visit) return new StillFinds(answer, null) { IsOnlyTheRows = isOnlyTheRows };

            var finds = new StillFinds(answer, photo.AskedAt is { } at ? tracker.Follow(answer, at) : null)
            { IsOnlyTheRows = isOnlyTheRows };
            if (answer.TakenAt is { } takenAt) _found.Add((takenAt, finds));
            if (_found.Count > MostKept) _found.RemoveAt(0);
            Somebody.Take(photo, finds);
            Vehicle.Take(photo, finds);
            Shown.Take(photo, finds);
            return finds;
        }
    }
}
