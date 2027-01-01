using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.CloseUps;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Judging;

/// <summary>What the person finder found for one question to a model.</summary>
/// <param name="Photo">The newest photo of the question, which the verdict is about.</param>
/// <param name="Finder">What it says of people.</param>
/// <param name="CloseUps">What goes along to be judged one by one.</param>
/// <param name="Visit">Who is there in the visit the photos are of.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record PhotoFinds(EyePhoto Photo, SpotterOpinion Finder, IReadOnlyList<CloseUp> CloseUps,
    VisitVerdicts Visit)
{
    /// <summary>What was found on the newest photo; none when the question went out before it was.</summary>
    public StillFinds? Newest { get; init; }

    /// <summary>The photos before the newest, and none found standing for one not looked at in time.</summary>
    public IReadOnlyList<(EyePhoto Photo, StillFinds? Finds)> Earlier { get; init; } = [];

    /// <summary>Whether the question is an ordinary look, and not about a few photos of a burst.</summary>
    public bool IsALook { get; init; }

    /// <summary>Whether it was still looking when the question had to go out.</summary>
    public bool IsLate => Newest is null;

    /// <summary>Whether it broke on one of the photos or wasn't there for it, and wasn't only too slow.</summary>
    public bool HasFailed => Earlier.Select(one => one.Finds).Append(Newest).Any(finds =>
        finds?.Answer is NotSpotted { Why: not (SpotterFailure.Busy or SpotterFailure.TooSlow) });

    /// <summary>The photos that were looked at, the newest last, and what was found.</summary>
    public IEnumerable<(EyePhoto Photo, StillFinds Finds)> ListLooked() =>
        from one in Earlier.Append((Photo, Finds: Newest))
        where one.Finds is { HasLooked: true }
        select (one.Photo, one.Finds!);

    /// <summary>The photos that weren't looked at, or not in time.</summary>
    public IEnumerable<EyePhoto> ListNotLooked() =>
        from one in Earlier.Append((Photo, Finds: Newest))
        where one.Finds is not { HasLooked: true }
        select one.Photo;

    /// <summary>The same with what was found meanwhile on the photos that weren't looked at in time.</summary>
    public PhotoFinds WithLate(Func<EyePhoto, StillFinds?> findDone)
    {
        var newest = FindNow((Photo, Newest));
        List<(EyePhoto Photo, StillFinds? Finds)> earlier = [.. Earlier.Select(one => (one.Photo, FindNow(one)))];
        return this with
        {
            Newest = newest,
            Earlier = earlier,
            Finder = SpotterOpinion.Of([.. earlier.Select(one => one.Finds), newest])
        };

        StillFinds? FindNow((EyePhoto Photo, StillFinds? Finds) one) =>
            one.Finds is { HasLooked: true } ? one.Finds : findDone(one.Photo) ?? one.Finds;
    }

    /// <summary>The same once the newest photo was looked at after all.</summary>
    public PhotoFinds With(StillFinds newest) => this with
    {
        Newest = newest,
        Finder = SpotterOpinion.Of([.. Earlier.Select(one => one.Finds), newest])
    };

    /// <summary>
    /// What an answer came to, about the newest photo with anybody on it, so whoever is told of is in the photo that
    /// goes with it.
    /// </summary>
    /// <param name="verdict">What the program makes of the answer.</param>
    /// <param name="model">What the model says.</param>
    /// <param name="sure">How many people are sure.</param>
    public WeighedLook Weigh(PersonVerdict? verdict, ModelOpinion model, int sure)
    {
        IReadOnlyList<(EyePhoto Photo, StillFinds? Finds)> all = [.. Earlier, (Photo, Newest)];
        foreach (var one in all) Visit.Faint.Note(one.Finds);
        var (photo, finds) = all.LastOrDefault(one => FoundPerson.ListIn(one.Finds).Count > 0, (Photo, null));
        return new WeighedLook(photo, verdict, model.Said, model.People, sure)
        {
            HasLooked = Finder.Said is not SpotterSaid.NotLooked,
            Found = Visit.Faint.ListTold(finds, model.People),
            Faint = Visit.Faint.List(finds, model.People),
            Followed = [.. (Newest?.Tracks?.Tracks ?? []).Select(track => track.Id)],
            IsUnclear = model.Beside.CloseUps.Any(one => one is CloseUpSeen.Person or CloseUpSeen.Unclear),
            IsInTheStory = IsALook
        };
    }
}
