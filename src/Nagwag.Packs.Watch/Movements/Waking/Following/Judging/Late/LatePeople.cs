using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;
using Nagwag.Packs.Watch.Movements.Story.Room.Maybe.Late;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Late;

/// <summary>
/// Sees to it that nobody the finder finds late is dropped: their set is raised with that photo, and they wait here to
/// be told. Neither a newer look that saw nobody nor a new visit changes that.
/// </summary>
/// <remarks>
/// Nobody can say whether two photos show the same person, so a visit goes by how many it knows of. Only a photo with
/// more of them than that is news.
/// </remarks>
/// <param name="raised">Hears of the photo and its set's new verdict, if it raised one. It never waits.</param>
internal sealed class LatePeople(Action<EyePhoto, WatchVerdict?> raised)
{
    /// <summary>The visit each photo came in, by the photo itself. It holds on to none.</summary>
    private readonly ConditionalWeakTable<object, VisitVerdicts> _visits = [];

    /// <summary>The set of each photo that the finder still has to look at, likewise.</summary>
    private readonly ConditionalWeakTable<object, JudgedSet> _sets = [];

    /// <summary>Those whose look somebody still waits for, who then raises the verdict.</summary>
    private readonly ConditionalWeakTable<object, object> _awaited = [];

    private readonly ConcurrentQueue<LatePerson> _waiting = [];

    /// <summary>Whether anybody waits to be told.</summary>
    public bool IsAny => !_waiting.IsEmpty;

    /// <summary>This photo of this visit has come and will be looked at.</summary>
    public void NoteCame(EyePhoto photo, VisitVerdicts visit) => _visits.AddOrUpdate(photo.Identity, visit);

    /// <summary>Nobody was seen in this question's photos, so those not looked at yet may show somebody.</summary>
    /// <param name="finds">What was found for the question by now.</param>
    /// <param name="model">What the model said.</param>
    /// <param name="before">What they came to.</param>
    /// <param name="findDone">What was found on a photo since.</param>
    public void Expect(PhotoFinds finds, ModelOpinion model, WatchVerdict before,
        Func<EyePhoto, StillFinds?> findDone)
    {
        var set = new JudgedSet(finds.Visit, model, before);
        IReadOnlyList<EyePhoto> photos = [.. finds.ListNotLooked()];
        foreach (var photo in photos) _sets.AddOrUpdate(photo.Identity, set);

        // One that was looked at just now was heard before it was expected, so it is heard again.
        foreach (var photo in photos)
            if (findDone(photo) is { } late)
                Hear(photo, late);
    }

    /// <summary>The verdict of this photo's set was raised by whoever waited for the look.</summary>
    public void NoteRaised(EyePhoto photo)
    {
        if (_sets.TryGetValue(photo.Identity, out var set)) set.NoteRaised();
    }

    /// <summary>Somebody waits for the look at this photo.</summary>
    public void Await(EyePhoto photo) => _awaited.AddOrUpdate(photo.Identity, this);

    /// <summary>They don't any more, and whatever they did, what was found by now is heard.</summary>
    public void AwaitNoMore(EyePhoto photo, StillFinds? finds)
    {
        _awaited.Remove(photo.Identity);
        if (finds is not null) Hear(photo, finds);
    }

    /// <summary>The finder has looked at this photo.</summary>
    public void Hear(EyePhoto photo, StillFinds finds)
    {
        // Also one that tells nobody anything now may show that somebody faint in the photo next to it is there.
        if (_visits.TryGetValue(photo.Identity, out var visit)) visit.Faint.Note(finds);
        if (ListSure(finds).Count == 0 || _awaited.TryGetValue(photo.Identity, out _)) return;

        if (_sets.TryGetValue(photo.Identity, out var set))
        {
            var verdict = set.Raise(finds, out var isFirst);
            Take(set.Visit, new LatePerson(photo, ListTold(finds, set.Visit), verdict), isFirst ? verdict : null);
        }
        // Of a visit that goes on, the next look sees to whoever is in its newest photos.
        else if (visit?.IsPast(photo) is true)
            Take(visit, new LatePerson(photo, ListTold(finds, visit), null), null);
    }

    /// <summary>
    /// This question was judged when its visit was over or had a newer look. Whoever the finder has in it is then told
    /// of by nobody else.
    /// </summary>
    /// <param name="finds">What was found for the question.</param>
    /// <param name="verdict">What it came to.</param>
    /// <param name="counted">How many people the model counted.</param>
    public void Hear(PhotoFinds finds, WatchVerdict verdict, int counted)
    {
        if (!finds.Visit.IsPast(finds.Photo)) return;

        var (photo, people) = finds.ListLooked()
            .Select(one => (one.Photo, People: ListTold(one.Finds, finds.Visit, counted)))
            .MaxBy(one => one.People.Count);
        if (people is { Count: > 0 }) Take(finds.Visit, new LatePerson(photo, people, verdict), null);
    }

    /// <summary>The next one to be told, once; none when nobody waits.</summary>
    public LatePerson? TakeNext() => _waiting.TryDequeue(out var next) ? next : null;

    /// <summary>The person asked for quiet, so nobody of until now is told of any more.</summary>
    public void Hush() => _waiting.Clear();

    private void Take(VisitVerdicts visit, LatePerson late, WatchVerdict? raisedTo)
    {
        var news = visit.TakeNew(late.People);
        if (news.Count > 0) _waiting.Enqueue(late with { New = news });
        if (news.Count > 0 || raisedTo is not null) raised(late.Photo, raisedTo);
    }

    /// <summary>The same without whoever is too faint to be told of.</summary>
    private static IReadOnlyList<FoundPerson> ListTold(StillFinds finds, VisitVerdicts visit, int counted = 0) =>
        [.. visit.Faint.ListTold(finds, counted).Where(one => !one.MayBeAnimal)];

    private static IReadOnlyList<FoundPerson> ListSure(StillFinds finds) =>
        [.. FoundPerson.ListIn(finds).Where(one => !one.MayBeAnimal)];
}
