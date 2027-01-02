using Nagwag.Devices.Contract.Camera.Pictures;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Messages.Finding;
using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Looks.Placing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.CloseUps;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Counting;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Looks;

/// <summary>
/// A full description of a photo, cut down to the people the verdict holds. All else in it stays: animals, vehicles,
/// things and what stands open.
/// </summary>
/// <param name="Reading">What is left of the description.</param>
/// <param name="Judged">The verdict it was held against.</param>
/// <param name="Counted">How many people that is, for sure and for maybe; none when nobody could tell.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record JudgedReading(StoryReading Reading, Judgement Judged, CountedPeople? Counted)
{
    /// <summary>
    /// The newer photo with somebody in it for which the rest of this empty one wasn't read; none as a rule.
    /// </summary>
    public EyePhoto? Sooner { get; init; }

    /// <summary>The description as far as this verdict bears it out.</summary>
    /// <param name="story">What the model said when it was asked for everything.</param>
    /// <param name="judged">The verdict.</param>
    /// <param name="hasOpen">Whether somebody who isn't muted may still be there.</param>
    public static JudgedReading Of(StoryReading story, Judgement judged, bool hasOpen)
    {
        var (verdict, look) = (judged.Verdict.Verdict, judged.Look);
        if (verdict is not PersonVerdict.Person)
        {
            // Nobody but a muted one is as good as nobody. Else no count says that somebody has gone.
            var isNobody = verdict is PersonVerdict.Nobody ||
                           (verdict is PersonVerdict.Maybe && look.SeesNobody && !hasOpen);
            var left = LeaveOutPeople(story) with { Count = isNobody ? 0 : null };
            return new JudgedReading(left, judged, isNobody ? CountedPeople.Nobody : CountMaybes(look, hasOpen));
        }

        var kept = Choose(story.Persons, look);
        // Whoever may as well be an animal is no place for somebody who is sure.
        ViewArea[] found = [.. look.Found.Where(one => !one.MayBeAnimal).Select(one => one.Area)];
        var places = new FoundPlaces(found);
        StoryPerson[] notSure = [.. story.Persons.Where((_, index) => !kept.Contains(index))];
        var persons = places.PlaceAll([.. kept.Select(index => story.Persons[index])], notSure);
        var cut = story with
        {
            Count = look.Sure,
            Persons = persons,
            Marks = PlaceMarks(KeepMarks(story.Marks, kept), persons)
        };

        // Words that writing in the photo may have given aren't passed on.
        IReadOnlyList<StoryPerson> others = story.WritingToYou ? [] : notSure;
        var maybes = places.PlaceAlike(others).Select(one => Sighting.SightingOf(one)).ToList();
        return new JudgedReading(cut, judged, new CountedPeople(look.Sure, CountMost(story, judged), maybes)
        {
            Undescribed = [.. places.Left.Skip(Math.Max(0, look.Sure - persons.Count))],
            IsOpen = hasOpen,
            Seen = look.About,
            Places = found
        });
    }

    /// <summary>What the short answer alone comes to, for a photo whose description came to nothing.</summary>
    public static StoryReading StandIn(CountReading count) =>
        new(count.Count, WritingToYou: false, [], [], Changed: "", CannotSee: count.Seen switch
        {
            PhotoClearness.TooDark => MessageText.Format(FindingMessage.TooDark),
            PhotoClearness.TooBlurred => MessageText.Format(FindingMessage.TooBlurred),
            _ => ""
        })
        { MayBeMore = true };

    /// <summary>With nobody sure: whoever the finder has or the model counts; none when neither could tell.</summary>
    private static CountedPeople? CountMaybes(WeighedLook look, bool hasOpen) => look.Verdict is null
        ? null
        : new CountedPeople(0, Math.Max(1, Math.Max(look.Found.Count, look.Counted)), [])
        {
            Undescribed = [.. look.Found.Select(one => one.Area)],
            IsOpen = hasOpen
        };

    /// <summary>
    /// The places in the list of as many people as are sure: whoever stands where the finder has somebody first, and
    /// then the first of the list.
    /// </summary>
    private static List<int> Choose(IReadOnlyList<StoryPerson> persons, WeighedLook look) =>
    [
        .. Enumerable.Range(0, persons.Count)
            .OrderByDescending(index => persons[index].Area is { } area &&
                                        look.Found.Any(found => Overlap.AreAlike(area, found.Area)))
            .Take(look.Sure).Order()
    ];

    /// <summary>The marks without anybody who isn't kept, each of the others by their new place in the list.</summary>
    public static PhotoMarks? KeepMarks(PhotoMarks? marks, List<int> kept) => marks is null
        ? null
        : marks with
        {
            Marks =
            [
                .. from mark in marks.Marks
                   where mark.PersonAt is { } at ? kept.Contains(at) : !mark.Kind.IsPerson()
                   select mark.PersonAt is { } before ? mark with { PersonAt = kept.IndexOf(before) } : mark
            ]
        };

    /// <summary>The marks with each person's round the box they were given.</summary>
    private static PhotoMarks? PlaceMarks(PhotoMarks? marks, IReadOnlyList<StoryPerson> persons) => marks is null
        ? null
        : marks with
        {
            Marks =
            [
                .. from mark in marks.Marks
                   let person = mark.PersonAt is { } at ? persons[at] : null
                   select person is { IsInABox: true, Area: { } box } ? mark with { Area = box } : mark
            ]
        };

    /// <summary>The same with nobody in it, and with no word that may mean somebody.</summary>
    private static StoryReading LeaveOutPeople(StoryReading story) => story with
    {
        Persons = [],
        Others =
        [
            .. from other in story.Others
               where !MarkKinds.MayMeanAPerson(other.Name)
               select MarkKinds.MayMeanAPerson(other.Does) ? other with { Does = "" } : other
        ],
        Changed = WithoutPeople(story.Changed),
        CannotSee = WithoutPeople(story.CannotSee),
        Marks = LeaveOutPeople(story.Marks),
        Opinion = SecondOpinion.None
    };

    /// <summary>The marks with nobody among them, and with no word that may mean somebody.</summary>
    public static PhotoMarks? LeaveOutPeople(PhotoMarks? marks) => marks is null
        ? null
        : marks with
        {
            Marks =
            [
                .. from mark in marks.Marks
                   where !mark.Kind.IsPerson() && !MarkKinds.MayMeanAPerson(mark.Name)
                   select mark with { Why = WithoutPeople(mark.Why) }
            ],
            Unplaced = [.. marks.Unplaced.Where(name => !MarkKinds.MayMeanAPerson(name))]
        };

    private static string WithoutPeople(string words) => MarkKinds.MayMeanAPerson(words) ? "" : words;

    /// <summary>The most people that anybody counted in this photo.</summary>
    public static int CountMost(StoryReading story, Judgement judged) =>
        Math.Max(story.MostPeople, Math.Max(judged.Look.Counted, judged.Look.Found.Count));
}
