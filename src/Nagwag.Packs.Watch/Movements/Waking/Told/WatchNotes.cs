using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Waking.Offering;
using Nagwag.Packs.Watch.Movements.Waking.Told.Seen;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;

namespace Nagwag.Packs.Watch.Movements.Waking.Told;

/// <summary>
/// What the watchman told the person while the chat runs, kept in memory alone. The teller fills it, on whatever thread
/// it tells from, while the chat reads it.
/// </summary>
/// <param name="clock">The time now and the person's zone, by which a note of another day has its date.</param>
public sealed class WatchNotes(TimeProvider clock)
{
    /// <summary>The most that is handed over or named at once, the newest ones.</summary>
    private const int MostAtOnce = 20;

    /// <summary>How long a photo still answers who is there now.</summary>
    private static readonly TimeSpan OfNow = TimeSpan.FromSeconds(15);

    /// <summary>How long it is said who was there last, when they aren't any more.</summary>
    private static readonly TimeSpan OfBefore = TimeSpan.FromMinutes(1);

    /// <summary>How long it still says who a sensor notices. A slow model may take a minute for one photo.</summary>
    private static readonly TimeSpan Lately = TimeSpan.FromMinutes(5);

    private volatile bool _isOfKeptAlone;

    private readonly Lock _gate = new();
    private readonly List<Kept> _kept = [];

    /// <summary>How many of them were handed over already.</summary>
    private int _taken;

    /// <summary>The look whose story was handed over last; none before the first.</summary>
    private DateTimeOffset? _storyTaken;

    /// <summary>The place of the one whose photo the program opened since the last handing over, if any.</summary>
    private int? _opened;

    /// <summary>Where the photos they speak of are kept; none until the waking has begun.</summary>
    internal OfferedPhotos? Photos { get; set; }

    /// <summary>What keeps each line beside its event's photos; none where nothing is kept.</summary>
    internal IPhotoKeeper? Keeper { get; set; }

    /// <summary>When an on-demand still was taken, on the same local clock as the notes.</summary>
    internal string TimeOfStill(DateTimeOffset? takenAt) => takenAt is { } at
        ? LocalTimes.Write(at, clock, "HH:mm:ss")
        : "an unknown time";

    /// <summary>What gives the visit's story as the newest look left it; none where no look is read for one.</summary>
    internal Func<ToldStory?>? Story { get; set; }

    /// <summary>What gives who the person finder has in the newest photo; none where nothing finds anybody.</summary>
    internal Func<FoundLately?>? Found { get; set; }

    /// <summary>
    /// Who the watch saw last and when, in one sentence of the program's own, while somebody counts as there; empty
    /// else. It never says that they are there now.
    /// </summary>
    public string TellLastSeen() => Story?.Invoke()?.LastSeen ?? "";

    /// <summary>
    /// Who the newest look showed, when and where, while that look is of the last minutes; empty else. Beside a sensor
    /// that notices something it says who that is.
    /// </summary>
    public string TellShownLately() => TellShown(Story?.Invoke(), Lately).Who;

    /// <summary>
    /// Who the newest photos show at this moment, for an answer that took long: whoever is there, or who was there last
    /// and when.
    /// </summary>
    public SeenLately TellSeen()
    {
        var story = Story?.Invoke();
        var now = TellShown(story, OfNow).Who;
        if (now.Length > 0 || Found?.Invoke() is not { LastAt: { } at } found)
            return SeenLately.Nobody with { Now = now };

        return clock.GetUtcNow() - at > OfBefore ? SeenLately.Nobody : new SeenLately("", found.Last, found.IsGone);
    }

    /// <summary>
    /// Whether the person's line is answered from the kept events alone, since the Eye couldn't be heard as they typed
    /// it. Then no other tool may run.
    /// </summary>
    public bool IsOfKeptAlone
    {
        get => _isOfKeptAlone;
        set => _isOfKeptAlone = value;
    }

    /// <summary>Keeps one thing told, as the person reads it.</summary>
    /// <param name="origin">Which sensors noticed it, and which kept photo it speaks of.</param>
    /// <param name="at">The time the person read with it: its photo's, and without one the movement's.</param>
    /// <param name="sentence">Its words, as the person reads them.</param>
    /// <param name="inFull">All that was seen, when those words are only a part of it.</param>
    public void Add(NewsOrigin origin, DateTimeOffset at, string sentence, string? inFull = null)
    {
        lock (_gate) _kept.Add(new Kept(at, origin.WokenBy, sentence, inFull, origin.Photo));
        var photo = origin.Photo is { } id ? Photos?.Find(id)?.Photo : null;
        Keeper?.NoteTold(new ToldLine(at, sentence, inFull, photo));
    }

    /// <summary>Keeps words the person didn't read, with the event of their photo alone.</summary>
    public void KeepAside(DateTimeOffset at, EyePhoto photo, string sentence) =>
        Keeper?.NoteTold(new ToldLine(at, sentence, InFull: null, photo) { IsAside = true });

    /// <summary>
    /// The program opened this photo for the person, which the AI hears with their next line. One it was never told of
    /// leaves nothing to hear, or "the photo" would mean the one before.
    /// </summary>
    public void NoteOpened(Guid photo)
    {
        lock (_gate) _opened = _kept.FindLastIndex(kept => kept.Photo == photo) is var at and >= 0 ? at : null;
    }

    /// <summary>
    /// What was told since this was last asked, each once, the oldest first, the visit so far when a look was made
    /// since, and the newest look's time beside the time now.
    /// </summary>
    public NewNotes TakeNew()
    {
        var story = Story?.Invoke();
        lock (_gate)
        {
            var from = Math.Max(_taken, _kept.Count - MostAtOnce);
            var leftOut = from - _taken;
            _taken = _kept.Count;
            var opened = _opened is { } place ? NoteAt(place) : null;
            _opened = null;
            // By the look and not by the words, since those change with each thing told, which goes along anyway.
            var isNew = story is not null && story.LookedAt != _storyTaken;
            var (shownAt, seenNow) = TellShown(story, OfNow);
            _storyTaken = story?.LookedAt ?? _storyTaken;
            return new NewNotes([.. Enumerable.Range(from, _kept.Count - from).Select(NoteAt)], leftOut, opened)
            {
                Story = isNew ? story!.Words : "",
                LookedAt = shownAt is { } at ? LocalTimes.Write(at, clock) : "",
                IsEyeAway = IsOfKeptAlone,
                SeenNow = seenNow,
                Now = shownAt is null ? "" : LocalTimes.Write(clock.GetUtcNow(), clock)
            };
        }
    }

    /// <summary>
    /// When the newest photo that anything looked at was taken, and whom it showed unless that is longer ago than this.
    /// The finder is done long before a model is, so once its photo is the newer one it alone says who is there.
    /// </summary>
    private (DateTimeOffset? At, string Who) TellShown(ToldStory? story, TimeSpan longest)
    {
        var (at, who) = Found?.Invoke() is { } found && (story is null || found.At > story.LookedAt)
            ? (found.At, found.Shown)
            : (story?.LookedAt, story?.Shown ?? "");
        return (at, clock.GetUtcNow() - at <= longest ? who : "");
    }

    /// <summary>The newest things told, the oldest of them first.</summary>
    internal IReadOnlyList<ToldNote> Newest()
    {
        lock (_gate)
        {
            var from = Math.Max(0, _kept.Count - MostAtOnce);
            return [.. Enumerable.Range(from, _kept.Count - from).Select(NoteAt)];
        }
    }

    /// <summary>The one with this number, if anything was told under it.</summary>
    internal ToldNote? Find(int number)
    {
        lock (_gate) return number > 0 && number <= _kept.Count ? NoteAt(number - 1) : null;
    }

    /// <summary>The newest one that speaks of this photo, if any does.</summary>
    internal ToldNote? FindBy(Guid photo)
    {
        lock (_gate) return _kept.FindLastIndex(kept => kept.Photo == photo) is var at and >= 0 ? NoteAt(at) : null;
    }

    /// <summary>The photo this number's note speaks of, while it is still kept.</summary>
    internal OfferedPhoto? FindPhoto(int number)
    {
        Guid? id;
        lock (_gate) id = number > 0 && number <= _kept.Count ? _kept[number - 1].Photo : null;

        return id is { } photo ? Photos?.Find(photo) : null;
    }

    /// <summary>Opens the photo this number's note speaks of, if it is still kept.</summary>
    internal Task<OpenedPhoto> TryShowAsync(int number, CancellationToken cancellationToken) =>
        FindPhoto(number) is { } offered
            ? Photos!.TryShowAsync(offered, cancellationToken)
            : Task.FromResult(OpenedPhoto.None);

    /// <summary>The note at this place, with whether its photo is still kept. Its number is its place from 1.</summary>
    private ToldNote NoteAt(int at)
    {
        var kept = _kept[at];
        var hasPhoto = kept.Photo is { } id && Photos?.Find(id) is not null;
        // Written as it is asked for, since a day may have passed since it was told.
        var time = LocalTimes.Write(kept.At, clock);
        return new ToldNote(at + 1, time, kept.WokenBy, kept.Sentence, hasPhoto, kept.InFull);
    }

    /// <summary>One thing told, as it is kept.</summary>
    private sealed record Kept(DateTimeOffset At, NoticingSensors WokenBy, string Sentence, string? InFull,
        Guid? Photo);
}
