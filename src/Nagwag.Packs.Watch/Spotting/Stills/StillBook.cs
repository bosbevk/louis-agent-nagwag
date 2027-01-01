using System.Runtime.CompilerServices;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Tracks;

namespace Nagwag.Packs.Watch.Spotting.Stills;

/// <summary>
/// Has the spotter look at each photo once, whoever asks for it, and keeps the answer with that photo for as long as
/// anybody else keeps the photo. Whoever asks sees to it that photos may be looked at now.
/// </summary>
/// <param name="spotter">What looks. It is somebody else's to let go.</param>
/// <param name="tracker">Follows people and animals from still to still.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
internal sealed class StillBook(ISpotter spotter, LocalTracker tracker)
{
    /// <summary>Held for each change of what is kept, and while the tracker follows, one at a time.</summary>
    private readonly Lock _gate = new();

    /// <summary>One photo at a time is looked at, in the order they were asked for.</summary>
    private readonly SemaphoreSlim _turn = new(1, 1);

    /// <summary>
    /// The look at each photo, by the photo's identity. It keeps no photo in memory, and lets an answer go with the
    /// last copy of its photo, so one that waits long to be read still has its own.
    /// </summary>
    private readonly ConditionalWeakTable<object, Task<StillFinds>> _looks = [];

    /// <summary>The looks of this visit that aren't over yet.</summary>
    private readonly List<Task> _running = [];

    /// <summary>The most photos whose boxes are kept, which is a minute and a half at one a second.</summary>
    private const int MostKept = 90;

    /// <summary>What was found in this visit's photos, in the order they were looked at.</summary>
    private readonly List<(DateTimeOffset At, StillFinds Finds)> _found = [];

    /// <summary>The newest photo of this visit with somebody in it.</summary>
    public NewestSomebody Somebody { get; } = new();

    /// <summary>The newest photo of this visit, while a vehicle is in it.</summary>
    public NewestVehicle Vehicle { get; } = new();

    /// <summary>The last photos of this visit with anything in them.</summary>
    public ShownPhotos Shown { get; } = new();

    private int _visit;
    private bool _hasTriedAll;

    /// <summary>Hears each time a photo was looked at, from whichever thread that was on. It never waits.</summary>
    public Action? Looked { get; set; }

    /// <summary>A new visit begins, and nobody of the one before is followed into it.</summary>
    public void BeginVisit()
    {
        lock (_gate)
        {
            _visit++;
            _hasTriedAll = false;
            _running.Clear();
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
    public async Task<StillFinds> LookAsync(EyePhoto photo, CancellationToken stop)
    {
        while (true)
        {
            stop.ThrowIfCancellationRequested();
            try
            {
                return await FindOrStart(photo, stop).WaitAsync(stop);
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

    /// <summary>
    /// Has a photo looked at beside all else. While another one is still looked at it is let go by, so none ever waits
    /// behind a row of old ones.
    /// </summary>
    public void LookBeside(EyePhoto photo, CancellationToken stop)
    {
        lock (_gate)
        {
            if (!stop.IsCancellationRequested && _running.TrueForAll(look => look.IsCompleted))
                _ = FindOrStart(photo, stop);
        }
    }

    /// <summary>What was found on this photo within this time; none when that isn't known by then.</summary>
    /// <param name="photo">The photo.</param>
    /// <param name="longest">The longest it is waited for. The look itself goes on.</param>
    /// <param name="clock">The time.</param>
    /// <param name="stop">What calls the look off.</param>
    public async Task<StillFinds?> LookWithinAsync(EyePhoto photo, TimeSpan longest, TimeProvider clock,
        CancellationToken stop)
    {
        var look = LookAsync(photo, stop);
        try
        {
            return await look.WaitAsync(longest, clock, stop);
        }
        catch (TimeoutException)
        {
            return null;
        }
    }

    /// <summary>The look at this photo that runs or is over, or a new one.</summary>
    private Task<StillFinds> FindOrStart(EyePhoto photo, CancellationToken stop)
    {
        lock (_gate)
        {
            if (_looks.TryGetValue(photo.Identity, out var known) && !known.IsCanceled) return known;

            var visit = _visit;
            // It joins the row here. The pool may start two looks the other way round, and then the later photo would
            // go first.
            var turn = _turn.WaitAsync(stop);
            var started = Task.Run(() => SpotAsync(photo, visit, turn, stop), CancellationToken.None);
            _looks.AddOrUpdate(photo.Identity, started);
            _running.RemoveAll(look => look.IsCompleted);
            _running.Add(started);
            return started;
        }
    }

    /// <summary>Waits for its turn, and has the spotter look unless it was called off by then.</summary>
    private async Task<StillFinds> SpotAsync(EyePhoto photo, int visit, Task turn, CancellationToken stop)
    {
        await turn;
        try
        {
            stop.ThrowIfCancellationRequested();
            var asked = new PhotoToSpot(photo.CaptureSequence, photo.ToPictureToRead(), photo.TakenAt, ChooseCare());
            var finds = Note(await AskAsync(asked, stop), photo, visit);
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

    /// <summary>All of the photo for the first one of the visit, and after that a piece in turn.</summary>
    private SpotterCare ChooseCare()
    {
        lock (_gate) return _hasTriedAll ? SpotterCare.NextPiece : SpotterCare.AllPieces;
    }

    /// <summary>Has the tracker follow this answer, unless it is of a visit that is over.</summary>
    private StillFinds Note(SpotterAnswer answer, EyePhoto photo, int visit)
    {
        lock (_gate)
        {
            if (visit != _visit) return new StillFinds(answer, null);

            // A look at all that ran out of time would do so each time. With no spotter there yet nothing was tried.
            _hasTriedAll |= answer is not NotSpotted { Why: SpotterFailure.Remaking or SpotterFailure.GivenUp };
            var finds = new StillFinds(answer, photo.AskedAt is { } at ? tracker.Follow(answer, at) : null);
            if (answer.TakenAt is { } takenAt) _found.Add((takenAt, finds));
            if (_found.Count > MostKept) _found.RemoveAt(0);
            Somebody.Take(photo, finds);
            Vehicle.Take(photo, finds);
            Shown.Take(photo, finds);
            return finds;
        }
    }
}
