using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Story.Room.Crowds;
using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Maybe;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Judging;

/// <summary>
/// Who is there in one visit, by all the verdicts on its photos: how many both saw, and who only may be there. A
/// question keeps the one of its own visit, however late its answer comes.
/// </summary>
/// <param name="limits">How long whoever may be there is looked at, and how often that is told.</param>
/// <param name="clock">The steady time.</param>
internal sealed class VisitVerdicts(MaybeLimits limits, TimeProvider clock)
{
    /// <summary>How many photos of nobody are remembered until the next look, the newest.</summary>
    private const int MostNobody = 20;

    /// <summary>Held for each verdict, since a burst's answers come beside the looks'.</summary>
    private readonly Lock _gate = new();

    /// <summary>The most people that the finder and a model both saw in one photo.</summary>
    private int _confirmed;

    /// <summary>When the newest photo with a verdict was asked for and taken; neither before the first.</summary>
    private (long? AskedAt, DateTimeOffset? TakenAt) _newest;

    /// <summary>When the photos were taken that showed nobody, as far as no look came after them.</summary>
    private readonly SortedSet<DateTimeOffset> _nobodyAt = [];

    /// <summary>The time of the newest look's photo; none before the first.</summary>
    private DateTimeOffset? _lookedAt;

    /// <summary>Those who may be there.</summary>
    public MaybePeople Maybes { get; } = new(limits, clock);

    /// <summary>
    /// Whether the finder saw no vehicle at all in an earlier look, and no look since then described one it found. The
    /// looks set it one after the other.
    /// </summary>
    public bool HadNoVehicle { get; private set; }

    /// <summary>Notes what this look has of vehicles.</summary>
    /// <param name="story">The description, held against the finder.</param>
    /// <param name="finds">What the finder found; none when it was too late.</param>
    public void NoteVehicles(StoryReading story, StillFinds? finds)
    {
        if (finds?.Answer is not Spotted { Vehicles: { } vehicles }) return;

        HadNoVehicle = vehicles.Count == 0 || (HadNoVehicle && !story.Others.Any(other => other.HasCome));
    }

    /// <summary>
    /// The verdict on a model's answer: how many are sure, and how many more only one of the two saw. It says from
    /// then on who is there, unless a newer photo said so already.
    /// </summary>
    public Judgement Judge(PhotoFinds finds, ModelOpinion model)
    {
        lock (_gate)
        {
            var judged = Weigh(finds, model);
            if (judged.Look.Verdict is PersonVerdict.Nobody && finds.Photo.TakenAt is { } at) NoteNobody(at);
            if (IsOlder(finds.Photo)) return judged;

            _confirmed = CountConfirmed(judged, finds.Finder);
            // A look that nobody could say anything of takes no other photo's place.
            if (judged.Look.Verdict is not null) _newest = (finds.Photo.AskedAt, finds.Photo.TakenAt);
            TakeMaybes(judged.Look);
            return judged;
        }
    }

    /// <summary>
    /// Whether any photo showed nobody between the look before and this one, a packet's too. This look is the one
    /// before from then on.
    /// </summary>
    /// <param name="at">When this look's photo was taken.</param>
    public bool TakeNobodyBefore(DateTimeOffset at)
    {
        lock (_gate)
        {
            var hadNobody = _nobodyAt.Any(one => one > _lookedAt && one < at);
            _nobodyAt.RemoveWhere(one => one <= at);
            _lookedAt = at;
            return hadNobody;
        }
    }

    /// <summary>A verdict that finds raised after it was given says who is there too, when it is the newest.</summary>
    public void Raise(PhotoFinds finds, WeighedLook look)
    {
        lock (_gate)
        {
            if (!IsOlder(finds.Photo)) TakeMaybes(look);
        }
    }

    /// <summary>Somebody counted this many people in a photo that was judged already.</summary>
    public void NoteMore(PhotoFinds finds, WeighedLook look, int counted)
    {
        lock (_gate)
        {
            if (!IsOlder(finds.Photo) && !IsACrowd(look)) Maybes.NoteMore(look, counted);
        }
    }

    private void NoteNobody(DateTimeOffset at)
    {
        _nobodyAt.Add(at);
        if (_nobodyAt.Count > MostNobody) _nobodyAt.Remove(_nobodyAt.Min);
    }

    /// <summary>In a crowd nobody is told of who may be there as well, so nobody is followed.</summary>
    private void TakeMaybes(WeighedLook look)
    {
        if (IsACrowd(look)) Maybes.Forget();
        else Maybes.Take(look);
    }

    private static bool IsACrowd(WeighedLook look) => look.Sure > 0 && Crowd.IsOne(look.About);

    /// <summary>Whether a newer photo than this one was judged already.</summary>
    private bool IsOlder(EyePhoto photo) => (photo, _newest) switch
    {
        // This computer's steady clock comes first, since an Eye's may be set back.
        ({ AskedAt: { } asked }, { AskedAt: { } newest }) => asked < newest,
        ({ TakenAt: { } taken }, { TakenAt: { } newest }) => taken < newest,
        _ => false
    };

    private Judgement Weigh(PhotoFinds finds, ModelOpinion model)
    {
        var finder = finds.Finder;
        var verdict = PersonJudge.Judge(finder.Said, model.Said);
        // Somebody both saw earlier in the visit is still there when only the finder misses them.
        if (_confirmed > 0 && (finder.Said, model.Said) is (SpotterSaid.None, ModelSaid.Person))
            verdict = PersonVerdict.Person;

        var sure = (verdict, finder.Said) switch
        {
            (not PersonVerdict.Person, _) => 0,
            (_, SpotterSaid.NotLooked) => model.People,
            _ => Math.Min(model.People, Math.Max(finder.People, _confirmed))
        };
        var maybes = sure == 0 || finder.Said is SpotterSaid.NotLooked
            ? 0
            : Math.Max(finder.People, model.People) - sure;
        var written = new WatchVerdict(finder.Said, model.Said, verdict, maybes, model.Beside, finds.CloseUps.Count)
        {
            TooFaint = finder.TooFaint
        };
        return new Judgement(written, finds.Weigh(verdict, model, sure));
    }

    /// <summary>How many both saw, now that this was judged.</summary>
    private int CountConfirmed(Judgement judged, SpotterOpinion finder)
    {
        var look = judged.Look;
        return (look.Verdict, finder.Said) switch
        {
            (PersonVerdict.Person, SpotterSaid.Person) when finder.People == look.Counted => look.Sure,
            (PersonVerdict.Person, SpotterSaid.Person) => Math.Max(_confirmed, look.Sure),
            // Both saw them go, so from here on one of the two alone makes nobody sure again.
            (PersonVerdict.Nobody, SpotterSaid.None) => 0,
            _ => _confirmed
        };
    }
}
