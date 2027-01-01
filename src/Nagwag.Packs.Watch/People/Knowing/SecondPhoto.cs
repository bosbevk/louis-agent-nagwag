using Nagwag.Packs.Watch.Reading.People;

namespace Nagwag.Packs.Watch.People.Knowing;

/// <summary>
/// Has nobody become new because a reader said once that they are somebody else, or since they fitted nobody once.
/// While they may be one of the visit they wait without a number, and the next clear picture of them decides.
/// </summary>
/// <remarks>
/// It takes what <see cref="PhotoMatch" /> made of the picture, and only looks at those with no number in it and at
/// those who may be somebody who waits.
/// </remarks>
/// <param name="look">What the reader said of the picture.</param>
/// <param name="match">What gives the picture its numbers.</param>
/// <param name="known">Everybody who is remembered.</param>
/// <param name="waiting">Those who wait since a picture before.</param>
internal sealed class SecondPhoto(LookReading look, PhotoMatch match, IReadOnlyList<KnownPerson> known,
    IReadOnlyList<Stranger> waiting)
{
    private readonly IReadOnlyList<(KnownPerson? Known, bool IsUnsure)> _kept = match.Match();

    private readonly IReadOnlyList<KnownPerson> _ofThisVisit =
        [.. known.Where(person => person.Whereabouts is not Whereabouts.Earlier)];

    /// <summary>Those whose number one in this picture may turn out to have, so nobody else waits for it.</summary>
    private readonly HashSet<KnownPerson> _taken = [];

    /// <summary>Who each person is, from left to right.</summary>
    public IReadOnlyList<Placing> Decide()
    {
        var again = FindAgain();
        var placings = new Placing[_kept.Count];
        // Those who waited already go first, and then whoever looks most like one they may be.
        var order = Enumerable.Range(0, _kept.Count).OrderBy(at => again[at] is null)
            .ThenByDescending(at => MayBe(at).Select(one => match.ClosenessOf(at, one)).FirstOrDefault());
        foreach (var at in order.ToList()) placings[at] = Place(at, again[at]);
        return placings;
    }

    /// <summary>Who this person is.</summary>
    private Placing Place(int at, Stranger? stranger)
    {
        if (look.Persons[at].IsUnclear) return new Placing(NumberReason.MayBeAnimal);

        // A poor picture decides nothing about whoever waits.
        if (stranger is not null && !match.IsClear(at))
        {
            _taken.Add(stranger.MayBe[0]);
            return new Placing(NumberReason.Waits, Stranger: stranger);
        }

        if (_kept[at] is { Known: { } kept, IsUnsure: var isUnsure }) return Keep(at, kept, isUnsure, stranger);

        var mayBe = MayBe(at);
        if (mayBe.FirstOrDefault(one => !_taken.Contains(one)) is not { } nearest)
            return PlaceNew(at, WhyNew(mayBe), stranger);
        var isElse = match.IsSomebodyElse(at);
        if (stranger is not null && isElse) return new Placing(NumberReason.ElseTwice, Stranger: stranger);
        if (stranger is { FitsNobody: true }) return new Placing(NumberReason.NobodyToBe, Stranger: stranger);

        _taken.Add(nearest);
        // The second picture doesn't say again that it is somebody else, so the doubt keeps the number.
        return stranger is null
            ? new Placing(NumberReason.Waits, Stranger: LetWait(at, mayBe, fitsNobody: !isElse))
            : Keep(at, nearest, isUnsure: true, stranger);
    }

    /// <summary>
    /// They are new, but for one whose word and clothes speak against everybody in a picture that shows too little of
    /// them, or in a light that hadn't settled: they wait.
    /// </summary>
    private Placing PlaceNew(int at, NumberReason why, Stranger? stranger)
    {
        if (why is not NumberReason.WordAndClothes || match.IsClear(at)) return new Placing(why, Stranger: stranger);

        IReadOnlyList<KnownPerson> left = [.. _ofThisVisit.Where(one => !IsPlaced(one))];
        return new Placing(NumberReason.Waits, Stranger: LetWait(at, left, fitsNobody: true));
    }

    /// <summary>Somebody who waits from this picture on, and may be one of these.</summary>
    private Stranger LetWait(int at, IReadOnlyList<KnownPerson> mayBe, bool fitsNobody) =>
        new(look.Persons[at], mayBe, fitsNobody, look.IsLightUnsettled);

    /// <summary>They keep this number. Whoever waited may be that one, which the person has to hear.</summary>
    private Placing Keep(int at, KnownPerson kept, bool isUnsure, Stranger? stranger)
    {
        var inDoubt = isUnsure || stranger is not null;
        var why = inDoubt ? NumberReason.InDoubt : NumberReason.BestFit;
        return new Placing(match.IsNamed(at) ? NumberReason.Named : why, kept, inDoubt, stranger);
    }

    /// <summary>Why somebody is new at once who may only be these, and none of them is free.</summary>
    private NumberReason WhyNew(IReadOnlyList<KnownPerson> mayBe)
    {
        if (_ofThisVisit.Count == 0) return NumberReason.NobodyToBe;

        var isFull = mayBe.Count > 0 || _ofThisVisit.All(IsPlaced);
        return isFull ? NumberReason.MorePeople : NumberReason.WordAndClothes;
    }

    /// <summary>
    /// Everybody of the visit whom this person may be, the nearest first: who has no place in this picture and isn't
    /// clearly somebody else by both the word and the looks.
    /// </summary>
    private IReadOnlyList<KnownPerson> MayBe(int at) =>
    [
        .. _ofThisVisit.Where(one => !IsPlaced(one) && !one.IsClearlyNot(look.Persons[at]))
            .OrderByDescending(one => match.ClosenessOf(at, one))
    ];

    /// <summary>Whether somebody in this picture keeps their number.</summary>
    private bool IsPlaced(KnownPerson one) => _kept.Any(kept => kept.Known == one);

    /// <summary>
    /// Which of those who wait each person of this picture is, if any: one with no number in it, or else with a number
    /// the one who waits may have.
    /// </summary>
    private Stranger?[] FindAgain()
    {
        var again = new Stranger?[_kept.Count];
        var pairs = from at in Enumerable.Range(0, _kept.Count)
                    from one in waiting
                    let kept = _kept[at].Known
                    where !look.Persons[at].IsUnclear &&
                          (kept is null || one.MayBe.Contains(kept)) && !one.Seen.IsClearlyNot(look.Persons[at])
                    orderby kept is null descending, match.ClosenessOf(at, one.Seen) descending
                    select (at, one);
        foreach (var (at, one) in pairs.ToList())
        {
            if (again[at] is null && !again.Contains(one)) again[at] = one;
        }

        return again;
    }
}
