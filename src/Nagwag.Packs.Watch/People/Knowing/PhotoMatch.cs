using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Reading.People;

namespace Nagwag.Packs.Watch.People.Knowing;

/// <summary>
/// Whose number each person of one picture keeps. The whole picture is matched at once, so nobody takes a number that
/// belongs to the one beside them, and no two of them share one.
/// </summary>
/// <remarks>
/// A doubt keeps the number. Only a reason takes it away: the reader clearly saw somebody who isn't on its list, there
/// are more people than there are numbers to keep, or both their word and their looks speak against it. The first of
/// these needs a second picture before anybody is new, which <see cref="SecondPhoto" /> sees to.
/// </remarks>
/// <param name="look">What the reader said of the picture.</param>
/// <param name="known">Everybody who is remembered, those seen last at the end.</param>
/// <param name="sent">The numbers on the list that went along with that very picture.</param>
/// <param name="mayBeMore">Whether anybody else counted more people in it than the reader did.</param>
/// <param name="followsTheLast">Whether it was taken by itself, a moment after the picture before.</param>
internal sealed class PhotoMatch(LookReading look, IReadOnlyList<KnownPerson> known, IReadOnlySet<int> sent,
    bool mayBeMore = false, bool followsTheLast = false)
{
    private readonly KnownPerson?[] _kept = new KnownPerson?[look.Persons.Count];
    private readonly bool[] _isNamed = new bool[look.Persons.Count];

    /// <summary>Whether one person is in this picture and the same one alone was in the picture before.</summary>
    private readonly bool _staysAlone = followsTheLast && !mayBeMore &&
        look.Reading is { People: PeopleSeen.One, WritingToYou: false } &&
        look.Persons is [{ IsUnclear: false } only] &&
        known.Where(one => one.Whereabouts is Whereabouts.Here).ToList() is [var before] &&
        (before.StaysInTheirTop(only) || before.StaysInTheirColour(only));

    /// <summary>
    /// Whom each person is, from left to right: none for somebody who keeps no number, and whether it is news that it
    /// may be them.
    /// </summary>
    public IReadOnlyList<(KnownPerson? Known, bool IsUnsure)> Match()
    {
        KeepNamed();
        // Whoever is here is somebody of this picture however they were read, unless they are clearly not.
        KeepBest(Whereabouts.Here, (person, before) => look.IsLightUnsettled || !before.IsClearlyNot(person));
        KeepBest(Whereabouts.Gone, (person, before) => before.Allows(person));
        KeepBest(Whereabouts.Earlier, (person, before) => before.Fits(person));
        return [.. look.Persons.Select((person, at) => (_kept[at], IsUnsure(person, at)))];
    }

    /// <summary>Whether this person has the number the reader gave them, once the numbers are given.</summary>
    public bool IsNamed(int at) => _isNamed[at];

    /// <summary>
    /// Whether the picture shows enough of this person to go by, in settled light and with no writing in it that is
    /// meant for the reader.
    /// </summary>
    public bool IsClear(int at) =>
        !look.IsLightUnsettled && !look.Reading.WritingToYou && !KnownPerson.IsPoor(look.Persons[at]);

    /// <summary>
    /// Whether the reader clearly saw that this person is nobody on its list. It isn't believed of one who was alone in
    /// the watch's photo just before and is alone now, in the same top or another garment of its colour.
    /// </summary>
    public bool IsSomebodyElse(int at) => look.Persons[at].IsSomebodyElse && IsClear(at) && !_staysAlone;

    /// <summary>Where this person is in the picture; none when the reader gave no place that can be used.</summary>
    public static ViewArea? AreaOf(LookReading look, int at) =>
        look.Marks?.Marks.FirstOrDefault(mark => mark.PersonAt == at)?.Area;

    /// <summary>The numbers the reader gave, where nothing speaks against them.</summary>
    private void KeepNamed()
    {
        // Writing meant for the reader may have told it a number.
        if (look.Reading.WritingToYou) return;

        foreach (var before in known.Where(before => sent.Contains(before.First.Number)))
        {
            var named = Enumerable.Range(0, _kept.Length)
                .Where(at => look.Persons[at].Like == before.First.Number && IsAllowed(look.Persons[at], before))
                .ToList();
            if (named.Count == 0) continue;

            var best = named.MaxBy(at => ClosenessOf(at, before));
            _kept[best] = before;
            // One person can't be in a picture twice, so with two of them the reader was in doubt.
            _isNamed[best] = named.Count == 1;
        }
    }

    /// <summary>Whether somebody whom the reader gave this number may keep it.</summary>
    private static bool IsAllowed(DescribedPerson person, KnownPerson before) =>
        !person.IsUnclear && !KnownPerson.IsPoor(person) &&
        (before.Whereabouts is Whereabouts.Earlier ? before.Fits(person) : before.Allows(person));

    /// <summary>
    /// Gives those left over the numbers left over of these, the closest two first. Then any two swap theirs for as
    /// long as the whole picture fits better that way.
    /// </summary>
    private void KeepBest(Whereabouts whereabouts, Func<DescribedPerson, KnownPerson, bool> mayBe)
    {
        var fits = (from at in Enumerable.Range(0, _kept.Length)
                    from before in known
                    where _kept[at] is null && !_kept.Contains(before) && before.Whereabouts == whereabouts &&
                          !look.Persons[at].IsUnclear && !IsSomebodyElse(at, before) && mayBe(look.Persons[at], before)
                    select (at, before)).ToDictionary(pair => pair, pair => ClosenessOf(pair.at, pair.before));
        foreach (var (at, before) in fits.OrderByDescending(pair => pair.Value).Select(pair => pair.Key))
        {
            if (_kept[at] is null && !_kept.Contains(before)) _kept[at] = before;
        }

        while (FindSwap(fits) is var (one, other)) (_kept[one], _kept[other]) = (_kept[other], _kept[one]);
    }

    /// <summary>Two people who fit better with each other's number than with their own; none when no two do.</summary>
    private (int One, int Other)? FindSwap(Dictionary<(int At, KnownPerson Before), double> fits)
    {
        var given = fits.Keys.Where(pair => _kept[pair.At] == pair.Before).ToList();
        return (from one in given
                from other in given
                where one.At < other.At &&
                      fits.TryGetValue((one.At, other.Before), out var first) &&
                      fits.TryGetValue((other.At, one.Before), out var second) &&
                      first + second > fits[one] + fits[other] + 1e-9
                select ((int, int)?)(one.At, other.At)).FirstOrDefault();
    }

    /// <summary>
    /// Whether the reader clearly saw that this is somebody else than this one. It can't say so of one who wasn't on
    /// its list, from a poor view, or in a picture with writing meant for it.
    /// </summary>
    private bool IsSomebodyElse(int at, KnownPerson before) =>
        IsSomebodyElse(at) && sent.Contains(before.First.Number);

    /// <summary>
    /// How well somebody fits one of before. Each look that is the same counts 2 and each that differs 2 against, so
    /// clear clothes count most. The place of the last picture counts 4, and one that shares nothing with it 2 against:
    /// that decides when little is seen of anybody. The word counts 2 either way, and the reader's own number 1.
    /// </summary>
    public double ClosenessOf(int at, KnownPerson before)
    {
        var person = look.Persons[at];
        var looks = 2 * person.Looks.CountCloseness(before.First.Looks);
        var word = person.Word == before.First.Word ? 2 : before.MayBeCalled(person.Word) ? 0 : -2;
        var named = !look.Reading.WritingToYou && person.Like == before.First.Number ? 1 : 0;
        var place = AreaOf(look, at) is { } now && before.Area is { } then ? 6 * Overlap.CountShare(now, then) - 2 : 0;
        return looks + word + named + place;
    }

    /// <summary>
    /// Whether the person has to hear that it may be this one: always when the reader said it is somebody else and
    /// couldn't know. Looks in a light that hadn't settled, now or of before, leave no doubt.
    /// </summary>
    private bool IsUnsure(DescribedPerson person, int at) => !_staysAlone && !look.IsLightUnsettled &&
        _kept[at] is { AreLooksUnsettled: false } before &&
        (person.IsSomebodyElse ||
         !(before.IsNoNews(person, _isNamed[at] || IsNobodyElseThere) || IsMisnamed(person, before)));

    /// <summary>
    /// Whether one person alone is there, before and now, so whoever fits them needs no number of the reader's. In a
    /// picture with writing meant for the reader nobody knows.
    /// </summary>
    private bool IsNobodyElseThere => !mayBeMore && _kept is [{ IsSurelyHere: true }] &&
                                      look.Reading is { People: PeopleSeen.One, WritingToYou: false } &&
                                      known.Count(one => one.Whereabouts is Whereabouts.Here) == 1;

    /// <summary>
    /// Whether the reader only took somebody who is still here for another who left, in another top. Their own clothes
    /// say who they are, so that wrong number is no doubt about them.
    /// </summary>
    private bool IsMisnamed(DescribedPerson person, KnownPerson before) =>
        before.Whereabouts is Whereabouts.Here && before.Allows(person) &&
        person.Looks.SpeakFor(before.First.Looks, isNearAllowed: false) &&
        !person.Looks.WearsAnotherTop(before.First.Looks) &&
        known.Any(one => one.First.Number == person.Like && one.LeftInAnotherTop(person));
}
