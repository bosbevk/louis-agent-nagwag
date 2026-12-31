using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Messages.Finding;
using Nagwag.Packs.Watch.Messages.Finding.Holes;
using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling;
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
/// <param name="Doubt">What an AI reads of people who only may be there too; empty when there are none.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record JudgedReading(StoryReading Reading, Judgement Judged, string Doubt)
{
    /// <summary>Who may be there beside the sure ones; none when nobody may.</summary>
    public MoreSeen? More { get; init; }

    /// <summary>The description as far as this verdict bears it out.</summary>
    /// <param name="story">What the model said when it was asked for everything.</param>
    /// <param name="judged">The verdict.</param>
    /// <param name="count">What it said when it was asked only who is there; none when that came to nothing.</param>
    /// <param name="hasOpen">Whether somebody who isn't muted may still be there.</param>
    public static JudgedReading Of(StoryReading story, Judgement judged, CountReading? count, bool hasOpen)
    {
        var (verdict, look) = (judged.Verdict.Verdict, judged.Look);
        if (verdict is not PersonVerdict.Person)
        {
            // Nobody but a muted one is as good as nobody. Else no count says that somebody has gone.
            var isNobody = verdict is PersonVerdict.Nobody ||
                           (verdict is PersonVerdict.Maybe && look.SeesNobody && !hasOpen);
            return new JudgedReading(LeaveOutPeople(story) with { Count = isNobody ? 0 : null }, judged, "");
        }

        var kept = Choose(story.Persons, look);
        var cut = story with
        {
            Count = look.Sure,
            Persons = [.. kept.Select(index => story.Persons[index])],
            Marks = KeepMarks(story.Marks, kept)
        };
        var most = CountMost(story, judged);
        if (most <= look.Sure) return new JudgedReading(cut, judged, "");

        // Words that writing in the photo may have given aren't passed on.
        IReadOnlyList<StoryPerson> others = story.WritingToYou
            ? []
            : [.. story.Persons.Where((_, index) => !kept.Contains(index))];
        return new JudgedReading(cut, judged, TellDoubt(story, judged, count, others))
        {
            More = new MoreSeen(most, [.. others.Select(Sighting.SightingOf)])
        };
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

    /// <summary>How many more there may be, by whom, and what was said of those who aren't sure.</summary>
    private static string TellDoubt(StoryReading story, Judgement judged, CountReading? count,
        IReadOnlyList<StoryPerson> others)
    {
        var finder = judged.Look.HasLooked ? judged.Look.Found.Count : (int?)null;
        var unsure = new HowManyIsUnsureHoles(CountWords.Tell(judged.Look.Sure), CountMost(story, judged),
            CountWords.Tell(finder), CountWords.Tell(count?.Count), CountWords.Tell(story.Count));
        var described = others.Select(who => new MaybeWhoHoles(FindingWords.TellOne(who)));
        return string.Join('\n',
        [
            MessageText.Format(FindingMessage.HowManyIsUnsure, unsure),
            .. described.Select(who => MessageText.Format(FindingMessage.MaybeWho, who))
        ]);
    }

    /// <summary>The most people that anybody counted in this photo.</summary>
    public static int CountMost(StoryReading story, Judgement judged) =>
        Math.Max(story.MostPeople, Math.Max(judged.Look.Counted, judged.Look.Found.Count));
}
