using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Spotting.Answers;

namespace Nagwag.Packs.Watch.Spotting.Stills.Waiting;

/// <summary>
/// Has the person finder look at every photo that comes in, whoever else wants it or doesn't. The newest goes first,
/// and the ones it had no time for wait until it has, also after their movement. One it was too slow for goes last.
/// </summary>
/// <remarks>
/// Producer and consumer, over a row that lets none go. One photo of the row at a time is with the finder, so a look
/// that needs its own photo waits behind one at most. Of a long row only the newest pictures are in memory.
/// </remarks>
/// <param name="book">What looks at each photo once.</param>
/// <param name="clock">The time.</param>
internal sealed class PhotosForTheFinder(StillBook book, TimeProvider clock)
{
    /// <summary>The most pictures in memory while files have the rest: a minute at two a second.</summary>
    public const int MostInMemory = 120;

    /// <summary>The most where no disk has them, ten minutes. Beyond that the oldest is never looked at.</summary>
    public const int MostWithNoFile = 1200;

    /// <summary>How often a photo is tried that the finder breaks on.</summary>
    private const int MostTries = 3;

    /// <summary>How long the finder is left alone when it can't look at anything.</summary>
    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(0.1);

    private readonly Lock _gate = new();

    /// <summary>Those that wait, in the order they came.</summary>
    private readonly List<WaitingPhoto> _waiting = [];

    private FinderCount _count = new(clock);
    private bool _isWorking;

    /// <summary>The file that has this photo by now; none where nobody keeps it.</summary>
    public Func<EyePhoto, string?>? FindFile { get; set; }

    /// <summary>Hears how each photo fared, once its last look is over. It never waits.</summary>
    public Action<RowLook>? Ended { get; init; }

    /// <summary>Keeps what was found on a photo, also nothing, as its look ends. It never waits.</summary>
    public Action<EyePhoto, Spotted>? Keep { get; set; }

    /// <summary>Hears of each photo of the watch as it comes, before its look can end. It never waits.</summary>
    public Action<EyePhoto>? Came { get; init; }

    /// <summary>Hears of each look of the row that ended, after that is kept. It never waits.</summary>
    public Action<EyePhoto, StillFinds>? Looked { get; init; }

    /// <summary>Takes in a photo that has just come, and never waits. Each comes here once.</summary>
    /// <param name="photo">The photo.</param>
    /// <param name="isNews">Whether what is found on it says who is there in the visit that goes on.</param>
    public void Add(EyePhoto photo, bool isNews)
    {
        var visit = isNews ? book.Expect(photo) : StillBook.NoVisit;
        if (isNews) Came?.Invoke(photo);
        WaitingPhoto? letGo;
        lock (_gate)
        {
            _waiting.Add(new WaitingPhoto(photo, visit, _count, clock.GetTimestamp()));
            _count.NoteCame(_waiting.Count);
            letGo = SaveMemory();
            if (!_isWorking)
            {
                _isWorking = true;
                _ = Task.Run(WorkAsync);
            }
        }

        if (letGo is not null) End(letGo, wasLookedAt: false);
    }

    /// <summary>A movement's photos are over. Gives their count, with those since the movement before.</summary>
    public FinderCount EndMovement()
    {
        lock (_gate)
        {
            var count = _count;
            _count = new FinderCount(clock);
            count.End();
            return count;
        }
    }

    /// <summary>
    /// Leaves the oldest picture to its file once too many are in memory. Gives the photo that has to go since no file
    /// has any of them.
    /// </summary>
    private WaitingPhoto? SaveMemory()
    {
        var inMemory = _waiting.Count(one => one.IsInMemory);
        foreach (var one in _waiting.Where(one => one.IsInMemory).Take(inMemory - MostInMemory))
            if (FindFile?.Invoke(one.Photo) is { } file)
            {
                one.HoldOnlyItsFile(file);
                inMemory--;
            }

        if (inMemory <= MostWithNoFile) return null;

        var oldest = _waiting.First(one => one.IsInMemory);
        _waiting.Remove(oldest);
        return oldest;
    }

    /// <summary>Has one after the other looked at until none waits.</summary>
    private async Task WorkAsync()
    {
        while (TakeNewest() is { } next)
        {
            var (photo, finds) = await LookAsync(next).ConfigureAwait(false);
            var answer = finds?.Answer;
            if (!MayStillBeLookedAt(answer, next))
            {
                if (finds is { Answer: Spotted spotted }) HandOn(photo, finds, spotted);
                if (finds?.Time is { } time) Tell(next, time, finds);
                End(next, answer is Spotted);
                continue;
            }

            if (answer is NotSpotted { Why: SpotterFailure.TooSlow }) next.TimesTooSlow++;
            PutBack(next);
            await Task.Delay(Pause, clock).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// What the finder says of this photo; nothing when its file is gone. A fault costs this photo a try and the others
    /// nothing.
    /// </summary>
    private async Task<(EyePhoto Photo, StillFinds? Finds)> LookAsync(WaitingPhoto one)
    {
        try
        {
            if (await one.ReadAsync().ConfigureAwait(false) is not { } photo) return (one.Photo, null);

            return (photo, await book.LookForTheRowAsync(photo, one.Visit).ConfigureAwait(false));
        }
        catch (Exception fault)
        {
            var failed = new NotSpotted(one.Photo.CaptureSequence, one.Photo.TakenAt, SpotterFailure.Failed, fault);
            return (one.Photo, new StillFinds(failed, null));
        }
    }

    /// <summary>Tells what was found. A fault in whoever hears it costs the other photos nothing.</summary>
    private void HandOn(EyePhoto photo, StillFinds finds, Spotted spotted)
    {
        try
        {
            Keep?.Invoke(photo, spotted);
            Looked?.Invoke(photo, finds);
        }
        catch (Exception)
        {
            // The photo was looked at all the same, and the row goes on.
        }
    }

    /// <summary>Tells how this photo fared. One whose look somebody else began sooner hasn't waited.</summary>
    private void Tell(WaitingPhoto one, LookTime time, StillFinds finds)
    {
        var waited = clock.GetElapsedTime(one.CameAt, time.BeganAt);
        var look = new RowLook(one.Photo, waited > TimeSpan.Zero ? waited : TimeSpan.Zero, time.Took,
            one.TimesTooSlow, finds.HasLooked, finds.PartOfView.Count);
        try
        {
            Ended?.Invoke(look);
        }
        catch (Exception)
        {
            // The photo was looked at all the same, and the row goes on.
        }
    }

    /// <summary>Whether the finder couldn't look now and may later.</summary>
    private static bool MayStillBeLookedAt(SpotterAnswer? answer, WaitingPhoto photo) => answer switch
    {
        NotSpotted { Cause: ObjectDisposedException } => false,
        // This very photo may be what it breaks on, and then the others have their turn.
        NotSpotted { Why: SpotterFailure.Failed } => ++photo.Tries < MostTries,
        NotSpotted => true,
        _ => false
    };

    private void PutBack(WaitingPhoto one)
    {
        lock (_gate) _waiting.Add(one);
    }

    private WaitingPhoto? TakeNewest()
    {
        lock (_gate)
        {
            var next = _waiting.OrderBy(one => one.TimesTooSlow)
                .ThenByDescending(one => one.Photo.CaptureSequence).FirstOrDefault();
            if (next is null) _isWorking = false;
            else _waiting.Remove(next);
            return next;
        }
    }

    private void End(WaitingPhoto one, bool wasLookedAt)
    {
        book.Somebody.NoteNoLonger(one.Photo);
        one.Count.NoteEnd(wasLookedAt);
    }
}
