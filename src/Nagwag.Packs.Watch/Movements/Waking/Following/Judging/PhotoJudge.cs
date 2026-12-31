using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Presence;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.CloseUps;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Judging;

/// <summary>
/// Has the person finder look before a model does, and weighs what the two say of who is there. It writes that down and
/// tells nobody, and no photo waits for it.
/// </summary>
/// <param name="book">What looks at each photo once.</param>
/// <param name="limits">How long it is waited for, and how many close-ups go along.</param>
/// <param name="log">Where each verdict is written down.</param>
/// <param name="clock">The time.</param>
internal sealed class PhotoJudge(StillBook book, SpotLimits limits, AwakeLog log, TimeProvider clock)
{
    /// <summary>The most people of this visit that the finder and a model both saw in one photo.</summary>
    private volatile int _confirmed;

    /// <summary>A new visit begins, of which nobody is known.</summary>
    public void BeginVisit()
    {
        _confirmed = 0;
        book.BeginVisit();
    }

    /// <summary>Has the finder look at a still beside all else, unless it is still busy with another one.</summary>
    public void NoteStill(EyePhoto still, CancellationToken stop) => book.LookBeside(still, stop);

    /// <summary>What the finder says of a still that a burst goes by.</summary>
    public async Task<VisitSubject> ObserveAsync(EyePhoto still, CancellationToken stop)
    {
        var finds = await book.LookAsync(still, stop);
        return finds switch
        {
            { HasLooked: false } => VisitSubject.NotLooked,
            _ when finds.Boxes.Any(box => box.Kind is SpottedKind.Person) => VisitSubject.Person,
            { Boxes.Count: > 0 } => VisitSubject.AnimalOnly,
            _ => VisitSubject.Absent
        };
    }

    /// <summary>What is found on a look's photo, with its close-ups. After a short while it goes on without.</summary>
    public Task<PhotoFinds> FindAsync(EyePhoto photo, CancellationToken stop) =>
        FindAsync([new SentPhoto(null, photo)], hasNumbers: false, limits.LookWaits, stop);

    /// <summary>
    /// The same for the photos of a packet, of which only the last is waited for. A photo without a number gives no
    /// close-up, since the model couldn't tell which one that is from.
    /// </summary>
    public Task<PhotoFinds> FindInPacketAsync(IReadOnlyList<SentPhoto> sent, CancellationToken stop) =>
        FindAsync(sent, hasNumbers: true, SpotLimits.PacketWaits, stop);

    /// <summary>
    /// Weighs a model's answer, writes the verdict down and gives it for a test's record. Finds that come after it can
    /// raise it, which <paramref name="raised"/> then hears.
    /// </summary>
    /// <param name="finds">What the finder found for the question.</param>
    /// <param name="model">What the model says.</param>
    /// <param name="raised">Hears the raised verdict.</param>
    /// <param name="stop">What ends the waiting for late finds.</param>
    public WatchVerdict Judge(PhotoFinds finds, ModelOpinion model, Action<WatchVerdict> raised, CancellationToken stop)
    {
        // A find that came while the model read counts at once, so no older verdict is ever written after it.
        var late = finds.IsLate ? book.FindDone(finds.Photo) : null;
        var finder = late is null ? finds.Finder : finds.WeighWith(late);
        var verdict = Weigh(finder, model, finds.CloseUps.Count);
        log.WriteVerdict(finds.Photo.TakenAt ?? clock.GetUtcNow(), verdict);
        if (finds.IsLate && late is null) _ = RaiseAsync(finds, model, verdict, raised, stop);
        return verdict;
    }

    private async Task<PhotoFinds> FindAsync(IReadOnlyList<SentPhoto> sent, bool hasNumbers, TimeSpan longest,
        CancellationToken stop)
    {
        var newest = sent[^1].Photo;
        var last = await book.LookWithinAsync(newest, longest, clock, stop);
        IReadOnlyList<StillFinds?> all = [.. sent.SkipLast(1).Select(one => book.FindDone(one.Photo)), last];

        var named = sent.Zip(all, (one, finds) => (Sent: one, Finds: finds))
            .Where(one => one.Finds is { Boxes.Count: > 0 } && (!hasNumbers || one.Sent.Number is not null))
            .Select(one => (one.Sent, one.Finds!)).ToList();
        // Cutting is work for the processor, so it has a thread of its own.
        IReadOnlyList<CloseUp> closeUps = named.Count == 0
            ? []
            : await Task.Run(() => CloseUpChoice.Cut(named, limits.CloseUps), stop);
        return new PhotoFinds(newest, SpotterOpinion.Of(all), closeUps, IsLate: last is null)
        {
            Earlier = [.. all.SkipLast(1)]
        };
    }

    /// <summary>The verdict, and how many more only one of the two saw.</summary>
    private WatchVerdict Weigh(SpotterOpinion finder, ModelOpinion model, int closeUps)
    {
        var confirmed = _confirmed;
        var verdict = PersonJudge.Judge(finder.Said, model.Said);
        // Somebody both saw earlier in the visit is still there when only the finder misses them.
        if (confirmed > 0 && (finder.Said, model.Said) is (SpotterSaid.None, ModelSaid.Person))
            verdict = PersonVerdict.Person;

        var maybes = (verdict, finder.Said) switch
        {
            (not PersonVerdict.Person, _) or (_, SpotterSaid.NotLooked) => 0,
            _ when finder.People > model.People => finder.People - model.People,
            _ => Math.Max(0, model.People - Math.Max(finder.People, confirmed))
        };
        if (verdict is PersonVerdict.Person && finder.Said is SpotterSaid.Person)
            _confirmed = Math.Max(confirmed, Math.Min(finder.People, model.People));

        return new WatchVerdict(finder.Said, model.Said, verdict, maybes, model.Beside, closeUps)
        {
            TooFaint = finder.TooFaint
        };
    }

    /// <summary>Waits for finds that weren't there in time, and tells when they raise the verdict.</summary>
    private async Task RaiseAsync(PhotoFinds finds, ModelOpinion model, WatchVerdict before,
        Action<WatchVerdict> raised, CancellationToken stop)
    {
        try
        {
            var finder = finds.WeighWith(await book.LookAsync(finds.Photo, stop));
            var after = PersonJudge.JudgeLate(before.Verdict, finder.Said, model.Said);
            if (after == before.Verdict) return;

            var verdict = before with
            {
                Finder = finder.Said,
                Verdict = after,
                TooFaint = finder.TooFaint
            };
            log.WriteVerdict(finds.Photo.TakenAt ?? clock.GetUtcNow(), verdict);
            raised(verdict);
        }
        catch (Exception)
        {
            // The look was over, or the record couldn't be written. The first verdict stands. Nobody waits for this.
        }
    }
}
