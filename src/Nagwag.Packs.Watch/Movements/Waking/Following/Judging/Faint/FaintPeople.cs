using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;
using Nagwag.Packs.Watch.Spotting.Stills;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Faint;

/// <summary>
/// Knows which of the people in a photo are too faint to be told of beside somebody surer: a second box the finder
/// doubts, which no photo next to it has and the model doesn't count. Somebody alone never is.
/// </summary>
/// <param name="maybes">Those who may be there. Beside one who never moved, anybody is as good as alone.</param>
internal sealed class FaintPeople(MaybePeople maybes)
{
    /// <summary>The most photos remembered, which is ten seconds at two a second.</summary>
    private const int MostKept = 20;

    /// <summary>How far anybody gets from one photo to the next, as a share of the picture.</summary>
    private const double FarthestStep = 0.15;

    /// <summary>How long after another a photo still comes next, at two a second.</summary>
    private static readonly TimeSpan LongestBetween = TimeSpan.FromSeconds(0.8);

    /// <summary>Held for each change, since a burst's answers and the row's come beside the looks'.</summary>
    private readonly Lock _gate = new();

    /// <summary>Who was in the last photos that were looked at, the surest first, by when each was taken.</summary>
    private readonly SortedList<DateTimeOffset, IReadOnlyList<FoundPerson>> _seen = [];

    /// <summary>This was found in a photo, next to which another may be.</summary>
    public void Note(StillFinds? finds)
    {
        if (finds is not { HasLooked: true, Answer.TakenAt: { } at }) return;

        lock (_gate)
        {
            _seen[at] = ListSurestFirst(finds);
            if (_seen.Count > MostKept) _seen.RemoveAt(0);
        }
    }

    /// <summary>Everybody of this photo but the faint ones.</summary>
    /// <param name="finds">What was found in it; none when it wasn't looked at.</param>
    /// <param name="counted">How many people the model counts in it.</param>
    public IReadOnlyList<FoundPerson> ListTold(StillFinds? finds, int counted = 0) =>
        [.. FoundPerson.ListIn(finds).Except(List(finds, counted))];

    /// <summary>The faint ones of this photo.</summary>
    /// <param name="finds">What was found in it; none when it wasn't looked at.</param>
    /// <param name="counted">How many people the model counts in it.</param>
    public IReadOnlyList<FoundPerson> List(StillFinds? finds, int counted)
    {
        Note(finds);
        var people = ListSurestFirst(finds);
        FoundPerson[] faint =
        [
            .. people.Where(one => !maybes.IsMuted(one)).Skip(Math.Max(1, counted)).Where(one => !one.IsLikely)
        ];
        return faint.Length == 0 || finds?.Answer.TakenAt is not { } at
            ? faint
            : [.. faint.Except(ListNextTo(at).SelectMany(next => ListInBoth(people, next)))];
    }

    private IReadOnlyList<IReadOnlyList<FoundPerson>> ListNextTo(DateTimeOffset at)
    {
        lock (_gate)
            return [.. _seen.Where(one => one.Key != at && (one.Key - at).Duration() <= LongestBetween)
                .Select(one => one.Value)];
    }

    /// <summary>
    /// Who of these is in the photo next to theirs too. Each takes the nearest there, the surest first, so a faint box
    /// round somebody surer never passes for them a moment ago.
    /// </summary>
    private static IEnumerable<FoundPerson> ListInBoth(IReadOnlyList<FoundPerson> people,
        IReadOnlyList<FoundPerson> next)
    {
        var left = next.ToList();
        foreach (var one in people)
        {
            var nearest = left.MinBy(one.CountStepTo);
            if (nearest is null || one.CountStepTo(nearest) > FarthestStep) continue;

            left.Remove(nearest);
            yield return one;
        }
    }

    private static IReadOnlyList<FoundPerson> ListSurestFirst(StillFinds? finds) =>
        [.. FoundPerson.ListIn(finds).Where(one => !one.MayBeAnimal).OrderByDescending(one => one.Score)];
}
