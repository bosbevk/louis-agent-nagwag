using Nagwag.Packs.Watch.Movements.Keeping.Finding.Pictures;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Ways;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Late;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Looks.Placing;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Presence;
using Nagwag.Packs.Watch.Movements.Waking.Timing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Reading.CloseUps;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Stills.Waiting;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Judging;

/// <summary>
/// Has the person finder look before a model does, and weighs what the two say of who is there. It writes that down and
/// keeps whoever only one of them sees, and no photo waits long for it.
/// </summary>
/// <param name="book">What looks at each photo once.</param>
/// <param name="limits">How long it is waited for, and how many close-ups go along.</param>
/// <param name="log">Where each verdict is written down.</param>
/// <param name="clock">The time.</param>
internal sealed class PhotoJudge(StillBook book, SpotLimits limits, AwakeLog log, TimeProvider clock)
{
    private volatile VisitVerdicts _visit = new(limits.Maybe, clock);

    // Made by whichever thread asks first, since both hand on to this judge.
    private PhotosForTheFinder? _photos;
    private LatePeople? _late;

    /// <summary>
    /// Who is there in the visit that goes on. A burst keeps the one it began in, since its answers may come later.
    /// </summary>
    public VisitVerdicts Visit => _visit;

    /// <summary>Those of this visit who may be there.</summary>
    public MaybePeople Maybes => _visit.Maybes;

    /// <summary>
    /// Where the last look had a vehicle. It goes on from visit to visit, or nobody could say of a car in a visit's
    /// first photo whether it came.
    /// </summary>
    public VehiclesBefore Vehicles { get; } = new();

    /// <summary>How often the person reads a line about those who may be there.</summary>
    public TimeSpan LinesEvery => limits.Maybe.LinesEvery;

    /// <summary>Hears each time an answer was weighed, from whichever thread that was on. It never waits.</summary>
    public Action? Weighed { get; set; }

    /// <summary>Hears each time the finder looked at a photo, likewise.</summary>
    public Action? Looked { get => book.Looked; set => book.Looked = value; }

    /// <summary>Which way each of this visit went, as far as the finder's boxes say by now.</summary>
    public IReadOnlyList<SeenWay> FindWays() =>
        SeenWays.Find(book.ListFound().Select(one => new FoundAt(one.At, one.Finds)));

    /// <summary>
    /// The newest photo after this one in which the finder has somebody, once there is one. Whoever may be there and
    /// never moves is left out.
    /// </summary>
    public Task<EyePhoto> WaitForSomebodyAsync(EyePhoto after, CancellationToken stop) =>
        book.Somebody.WaitForAfterAsync(after, HasAnybody, stop);

    /// <summary>
    /// The newest photo after this one that may show somebody new, once there is one: more people than were in it, or
    /// anybody after a photo of nobody.
    /// </summary>
    /// <param name="after">The photo of the last look.</param>
    /// <param name="known">How many people that look had.</param>
    /// <param name="stop">What ends the waiting.</param>
    public Task<EyePhoto> WaitForSomebodyNewAsync(EyePhoto after, int known, CancellationToken stop) =>
        book.Somebody.WaitForAfterAsync(after, MayBeNew(after, known), stop);

    /// <summary>Whether there is such a photo by now.</summary>
    public bool SeesSomebodyNewSince(EyePhoto photo, int known) =>
        book.Somebody.FindAfter(photo, MayBeNew(photo, known)) is not null;

    /// <summary>Tells of a later photo whether it may show somebody who isn't in this one.</summary>
    private Func<StillFinds, bool> MayBeNew(EyePhoto after, int known)
    {
        var (faint, most) = (Visit.Faint, Math.Max(known, Visit.Faint.ListTold(book.FindDone(after)).Count));
        return finds => HasAnybody(finds) &&
            (faint.ListTold(finds).Count > most || book.Somebody.CameAfterNobody(after));
    }

    /// <summary>The newest photo of nobody, once two after whoever the finder had clearly are; none before.</summary>
    public EyePhoto? FindEmptied() => book.Somebody.FindEmptied();

    /// <summary>Whether the finder has somebody by now in a photo after this one.</summary>
    public bool SeesSomebodySince(EyePhoto photo) => book.Somebody.FindAfter(photo, HasAnybody) is not null;

    /// <summary>
    /// Whether nobody and nothing that may be gone in the next photo is in this one: the finder and the model both saw
    /// nobody, and there is no animal in it and no car that came.
    /// </summary>
    public bool IsClearlyEmpty(EyePhoto photo, WatchVerdict verdict) =>
        verdict is { Verdict: PersonVerdict.Nobody, Finder: SpotterSaid.None, TooFaint: 0 } &&
        book.FindDone(photo) is { Boxes.Count: 0 } finds && !Vehicles.ShowsNew(photo, finds);

    /// <summary>The photos of this visit that the finder looked at, the oldest first, and what it found.</summary>
    public IReadOnlyList<(DateTimeOffset At, StillFinds Finds)> ListLooked() =>
        [.. book.ListFound().Where(one => one.Finds.HasLooked).DistinctBy(one => one.At).OrderBy(one => one.At)];

    /// <summary>
    /// The photo that was taken then, with the finder's own boxes on it; none when it isn't kept any more.
    /// </summary>
    public OfferedPhoto? FindShown(DateTimeOffset takenAt)
    {
        if (book.Shown.Find(takenAt) is not var (photo, finds) || finds.Answer is not Spotted spotted) return null;

        var people = FoundPerson.ListIn(finds).Count;
        var marks = new KeptSight([.. spotted.Boxes, .. spotted.Vehicles ?? []], Story: null).ToMarks();
        return new OfferedPhoto(photo, marks, LookReading.CountMost(PeopleSeen.CannotTell, people), people);
    }

    /// <summary>A new visit begins, of which nobody is known.</summary>
    public void BeginVisit()
    {
        _visit.End();
        _visit = new VisitVerdicts(limits.Maybe, clock);
        book.BeginVisit();
    }

    /// <summary>Has the finder look at every photo that comes in, whoever else wants it.</summary>
    public PhotosForTheFinder Photos => LazyInitializer.EnsureInitialized(ref _photos, () => new(book, clock)
    {
        Came = photo => Late.NoteCame(photo, _visit),
        Ended = log.Bursts.WriteLook,
        Looked = (photo, finds) =>
        {
            log.Bursts.WriteOnlyInTheRow(photo, finds, clock);
            Late.Hear(photo, finds);
        }
    });

    /// <summary>Whoever was found too late for the look or the packet their photo was in.</summary>
    public LatePeople Late => LazyInitializer.EnsureInitialized(ref _late, () => new((photo, verdict) =>
    {
        if (verdict is not null) Write(photo, verdict);
        else Weighed?.Invoke();
    }));

    /// <summary>
    /// Whether the newest photo has a car where the last look had none. Of one place it says so once.
    /// </summary>
    public bool OwesACarALook() => book.Vehicle.TryAsk(Vehicles.ShowsNew);

    /// <summary>All that is known by now of what the finder made of this photo; none while it still looks.</summary>
    public StillFinds? FindDone(EyePhoto photo) => book.FindDone(photo);

    /// <summary>What was found in this photo by now, for whoever keeps it; none while it wasn't looked at.</summary>
    public FoundInPhoto? ListFound(EyePhoto photo) =>
        book.FindDone(photo)?.Answer is Spotted spotted ? FoundInPhoto.Of(spotted) : null;

    /// <summary>
    /// What the finder says of a still that a burst goes by. Whoever may be there and never moves counts only when
    /// they are due for a check.
    /// </summary>
    public async Task<VisitSubject> ObserveAsync(EyePhoto still, CancellationToken stop)
    {
        var finds = await book.LookAsync(still, stop);
        var people = FoundPerson.ListIn(finds);
        return finds switch
        {
            { HasLooked: false } => VisitSubject.NotLooked,
            _ when people.Any(one => !Maybes.IsMuted(one)) => VisitSubject.Person,
            _ when people.Count > 0 => VisitSubject.Uncertain,
            { Boxes.Count: > 0 } => VisitSubject.AnimalOnly,
            _ => VisitSubject.Absent
        };
    }

    /// <summary>What is found on a look's photo, with its close-ups. After a short while it goes on without.</summary>
    public async Task<PhotoFinds> FindAsync(EyePhoto photo, CancellationToken stop)
    {
        var finds = await FindAsync([new SentPhoto(null, photo)], Visit, hasNumbers: false, limits.LookWaits, stop);
        if (finds.Newest is not null) NoteStep(photo, LookStep.Finder);
        return finds with { IsALook = true };
    }

    /// <summary>This step of a look at this photo is done now, which the log tells of a visit's first line.</summary>
    public void NoteStep(EyePhoto photo, LookStep step) => log.FirstLine.Note(photo, step, clock);

    /// <summary>
    /// The same for the photos of a packet, each of which is looked at while the finder has the time. A photo without a
    /// number gives no close-up, since the model couldn't tell which one that is from.
    /// </summary>
    /// <param name="sent">The photos.</param>
    /// <param name="visit">The visit they are of, which may be over by now.</param>
    /// <param name="stop">What calls it off.</param>
    public Task<PhotoFinds> FindInPacketAsync(IReadOnlyList<SentPhoto> sent, VisitVerdicts visit,
        CancellationToken stop) => FindAsync(sent, visit, hasNumbers: true, SpotLimits.PacketWaits, stop);

    /// <summary>
    /// Weighs a model's answer, writes the verdict down and keeps whoever may be there. Finds that come after it can
    /// raise it, which <paramref name="raised"/> then hears.
    /// </summary>
    /// <param name="finds">What the finder found for the question.</param>
    /// <param name="model">What the model says.</param>
    /// <param name="raised">Hears the raised verdict.</param>
    /// <param name="stop">What ends the waiting for late finds.</param>
    public Judgement Judge(PhotoFinds finds, ModelOpinion model, Action<WatchVerdict> raised, CancellationToken stop)
    {
        // A find that came while the model read counts at once, so no older verdict is ever written after it.
        finds = finds.WithLate(book.FindDone);
        var judged = finds.Visit.Judge(finds, model);
        Write(finds.Photo, judged.Verdict);
        var isAwaited = finds.IsLate && GoesOn(finds.Visit);
        if (isAwaited) Late.Await(finds.Photo);
        if (judged.Verdict.Verdict is null or PersonVerdict.Nobody)
            Late.Expect(finds, model, judged.Verdict, book.FindDone);
        else Late.Hear(finds, judged.Verdict, model.People);
        if (isAwaited) _ = RaiseAsync(finds, model, judged.Verdict, raised, stop);
        return judged;
    }

    /// <summary>
    /// The description with no more people than it lists, when it counts more than that. The odd count is written down.
    /// </summary>
    public StoryReading HoldToItsList(StoryReading story, EyePhoto photo)
    {
        if (!story.CountsPastItsList) return story;

        log.WriteCountLeftOut(photo.TakenAt ?? clock.GetUtcNow(), story.Count!.Value, story.Persons.Count);
        return story with { Count = story.Persons.Count };
    }

    private async Task<PhotoFinds> FindAsync(IReadOnlyList<SentPhoto> sent, VisitVerdicts visit, bool hasNumbers,
        TimeSpan longest, CancellationToken stop)
    {
        var (newest, began) = (sent[^1].Photo, clock.GetTimestamp());
        // The finder's time is for the visit that goes on. Of one before, only what was found by now counts.
        var last = GoesOn(visit) ? await book.LookWithinAsync(newest, longest, clock, stop) : book.FindDone(newest);
        var hasTime = GoesOn(visit) && last is not null;
        var earlier = await FindEarlierAsync(sent.SkipLast(1), hasTime, began, longest, stop);
        IReadOnlyList<StillFinds?> all = [.. earlier, last];

        var named = sent.Zip(all, (one, finds) => (Sent: one, Finds: finds))
            .Where(one => one.Finds is { Boxes.Count: > 0 } && (!hasNumbers || one.Sent.Number is not null))
            .Select(one => (one.Sent, one.Finds!)).ToList();
        // Cutting is work for the processor, so it has a thread of its own.
        IReadOnlyList<CloseUp> closeUps = named.Count == 0
            ? []
            : await Task.Run(() => CloseUpChoice.Cut(named, limits.CloseUps, visit.Maybes), stop);
        return new PhotoFinds(newest, SpotterOpinion.Of(all), closeUps, visit)
        {
            Newest = last,
            Earlier = [.. sent.Zip(all, (one, finds) => (one.Photo, finds)).SkipLast(1)]
        };
    }

    /// <summary>
    /// What was found on a packet's photos before its newest. One the finder passed over is looked at now, while it
    /// has the time, and all of them together wait no longer than one would.
    /// </summary>
    private async Task<IReadOnlyList<StillFinds?>> FindEarlierAsync(IEnumerable<SentPhoto> sent, bool hasTime,
        long began, TimeSpan longest, CancellationToken stop)
    {
        List<StillFinds?> all = [];
        foreach (var (_, photo) in sent)
        {
            var finds = book.FindDone(photo);
            var left = longest - clock.GetElapsedTime(began);
            // One after the other, so a look at a newer photo never waits behind all of these.
            if (finds is null && hasTime && left > TimeSpan.Zero)
            {
                finds = await book.LookWithinAsync(photo, left, clock, stop);
                hasTime = finds is not null;
            }

            all.Add(finds);
        }

        return all;
    }

    private bool HasAnybody(StillFinds finds) => FoundPerson.ListIn(finds).Any(one => !Maybes.IsMuted(one));

    /// <summary>Whether this is the visit that goes on, and not one before.</summary>
    private bool GoesOn(VisitVerdicts visit) => ReferenceEquals(visit, _visit);

    /// <summary>Writes the verdict down with its photo's time, once the visit has it.</summary>
    private void Write(EyePhoto photo, WatchVerdict verdict)
    {
        log.WriteVerdict(photo.TakenAt ?? clock.GetUtcNow(), verdict);
        Weighed?.Invoke();
    }

    /// <summary>Waits for finds that weren't there in time, and tells when they raise the verdict.</summary>
    private async Task RaiseAsync(PhotoFinds finds, ModelOpinion model, WatchVerdict before,
        Action<WatchVerdict> raised, CancellationToken stop)
    {
        try
        {
            var found = finds.With(await book.LookAsync(finds.Photo, stop));
            var after = PersonJudge.JudgeLate(before.Verdict, found.Finder.Said, model.Said);
            if (after == before.Verdict) return;

            var verdict = before with
            {
                Finder = found.Finder.Said,
                Verdict = after,
                TooFaint = found.Finder.TooFaint
            };
            var sure = after is PersonVerdict.Person ? Math.Min(model.People, found.Finder.People) : 0;
            // The look was told of by now, so whoever is sure only since then has to be told here.
            found.Visit.Raise(found, (found with { IsALook = false }).Weigh(after, model, sure));
            Late.NoteRaised(found.Photo);
            Write(found.Photo, verdict);
            raised(verdict);
        }
        catch (Exception)
        {
            // The look was over, or the record couldn't be written. The first verdict stands. Nobody waits for this.
        }
        finally
        {
            // A newer look or a new visit may have kept them from being told.
            Late.AwaitNoMore(finds.Photo, book.FindDone(finds.Photo));
        }
    }
}
