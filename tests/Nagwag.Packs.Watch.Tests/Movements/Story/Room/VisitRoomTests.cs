using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Reading.Story;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room;

/// <summary>
/// What a visit comes to look by look: who is there keeps their number and name through a weak reader's doubts, and
/// each change is told once and in order.
/// </summary>
public sealed class VisitRoomTests
{
    // The reader names whom it knows from its list. The first look has no list, so its number counts for nothing there.
    private const string Man = "man hoodie black none boots 1";
    private const string Other = "man shirt red cap sandals 2";

    /// <summary>
    /// A whole visit through a weak reader. A turned back, other light and a cat read as a dog once give nobody new,
    /// and all that really happens is told.
    /// </summary>
    [Test]
    public void AWholeVisit_IsToldInOrder()
    {
        var visit = new PlayedVisit();
        var cat = What("cat white small", "white cat");
        string[] told =
        [
            visit.See(Who(Man, "walking"), cat),
            visit.See(Who(Man, "sitting"), cat),
            // He turns away in other light, and the cat is read as a dog.
            visit.See(Who("person jacket blue cannot_tell cannot_tell ?", "sitting", holds: null),
                What("dog white small", "small white dog")),
            visit.See(Who(Man, "sitting", holds: "cup"), cat),
            visit.See(Who(Man, "sitting", "drinks from the cup", "white cup"), cat),
            visit.See(Who(Man, "sitting", "is drinking", "cup"), cat),
            visit.See(Who(Man, "sitting"), cat),
            visit.See(Who(Man, "sitting"), Who(Other, "standing", spot: "right"), cat),
            visit.See(Who(Man, "sitting"), Who(Other, "leaving", spot: "right"), cat),
            visit.See(Who(Man, "sitting"), cat),
            visit.See(Who(Man, "sitting"), cat),
            visit.See(cat),
            visit.See(cat),
            visit.See(Who("man overall green beanie shoes else", "standing"), cat),
            visit.See(Who("man overall green beanie shoes 3", "standing"), cat)
        ];

        Assert.That(told, Is.EqualTo(new[]
        {
            "Man 1 is there: in the middle, walking. The cat is there: on the left.",
            "Man 1 is sitting now.",
            // Near choices are no difference and the next look can tell, so neither doubt is ever said.
            "",
            "Man 1 now holds: cup.",
            "Man 1: drinks from the cup.",
            "",
            "Man 1 no longer holds: cup.",
            "Man 2 is there: on the right, standing.",
            "Man 2 is leaving now.",
            "",
            "Man 2 has left.",
            "",
            "Man 1 is no longer seen, and wasn't seen leaving.",
            // In another garment of another colour he is neither of the two who left.
            "Man 3 is there: in the middle, standing.",
            ""
        }));
    }

    /// <summary>The story answers who is here, since when, and what they did, and says what it doesn't know.</summary>
    [Test]
    public void TheStory_AnswersWhoSinceWhenAndWhatTheyDid()
    {
        var visit = new PlayedVisit();
        visit.See(Who(Man, "walking"));
        visit.See(Who(Man, "sitting", "reads", "book"), Who(Other, "standing", spot: "left"));
        visit.IsQuiet = true;
        visit.See(Who(Man, "sitting", "reads", "book"), What("cat white small", "white cat"));

        Assert.That(visit.Story, Is.EqualTo("""
            Last look, 14:00:06: 1 person.
            man 1: here since 14:00:00, last seen 14:00:06, in the middle, sitting, reads, holds: book
            - 14:00:00 is there: in the middle, walking
            - 14:00:03 is sitting now
            - 14:00:03 now holds: book
            - 14:00:03 reads
            the cat: here since 14:00:06, last seen 14:00:06, on the left
            - 14:00:06 is there: on the left
            man 2: gone, wasn't seen leaving, first seen 14:00:03, last seen 14:00:03, on the left, standing
            - 14:00:03 is there: on the left, standing
            - 14:00:06 is no longer seen, and wasn't seen leaving
            The person was told:
            - 14:00:00 Man 1 is there: in the middle, walking.
            - 14:00:03 Man 1 is sitting now. Man 1 now holds: book. Man 1: reads. Man 2 is there: on the left, standing.
            - 14:00:06 Man 2 is no longer seen, and wasn't seen leaving. The cat is there: on the left.
            """));
    }

    /// <summary>What wasn't told, since the telling failed, waits for the next look and is told once.</summary>
    [Test]
    public void WhatWasNotTold_IsToldWithTheNextLook()
    {
        var visit = new PlayedVisit();
        visit.See(Reading(1, Who(Man)), isTold: false);

        var next = visit.See(Who(Man, "sitting"));

        Assert.That((next, visit.See(Who(Man, "sitting"))),
            Is.EqualTo(("Man 1 is there: in the middle. Man 1 is sitting now.", "")));
    }

    /// <summary>A doubt is told once, and not again at each look while it goes on.</summary>
    [Test]
    public void ADoubt_IsToldOnce()
    {
        var visit = new PlayedVisit();
        visit.See(Who(Man));
        var doubt = Who("person cannot_tell cannot_tell cannot_tell cannot_tell ?");

        string[] told = [visit.See(doubt), visit.See(doubt), visit.See(doubt), visit.See(Who(Man))];

        Assert.That(told,
            Is.EqualTo(new[] { "", "I can't see enough to tell if this is still man 1.", "", "" }));
    }

    /// <summary>
    /// People the reader counts and doesn't list are told of by their count, once, and again when there are more.
    /// </summary>
    [Test]
    public void PeopleWhoAreOnlyCounted_AreTold()
    {
        var visit = new PlayedVisit();

        string[] told =
        [
            visit.See(Reading(1)), visit.See(Reading(1)), visit.See(Reading(3, Who(Man))),
            visit.See(Reading(3, Who(Man))), visit.See(Reading(1, Who(Man))), visit.See(Reading(2, Who(Man)))
        ];

        Assert.That(told, Is.EqualTo(new[]
        {
            "I count 1 person.", "", "Man 1 is there: in the middle. I count 3 people.", "", "", "I count 2 people."
        }));
    }

    /// <summary>
    /// An answer that can't be sure who is there takes nobody away: one that broke off, one that counts more than it
    /// lists, and one that can't tell.
    /// </summary>
    [Test]
    public void APoorAnswer_TakesNobodyAway([Values(0, 1, 2)] int which)
    {
        var visit = new PlayedVisit();
        var cat = What("cat white small", "white cat");
        visit.See(Who(Man), Who(Other), cat);
        StoryReading[] poor =
        [
            new(2, false, [], [], "", "") { MayBeMore = true },
            Reading(2, Who(Man)),
            new(null, false, [], [], "", "dark")
        ];

        for (var look = 0; look < 3; look++) visit.See(poor[which] with { Others = which == 1 ? [cat] : [] });

        Assert.That(visit.Story, Does.Not.Contain("no longer seen"));
    }

    /// <summary>
    /// A cat that one look leaves out hasn't gone. After two clear ones without it, it has, and one that is clearly
    /// another is new.
    /// </summary>
    [Test]
    public void ACat_IsGoneOnlyAfterTwoLooksWithoutIt()
    {
        var visit = new PlayedVisit();
        var cat = What("cat white small", "white cat");
        visit.See(cat);

        string[] told =
        [
            visit.See(), visit.See(cat), visit.See(), visit.See(), visit.See(cat),
            visit.See(cat, What("cat black large", "black cat")),
            visit.See(cat, What("cat black large", "black cat"), What("dog brown large", "brown dog"))
        ];

        Assert.That(told, Is.EqualTo(new[]
        {
            "", "", "", "The cat is no longer seen, and wasn't seen leaving.",
            "The cat is back, I think: on the left.", "Cat 2 is there: on the left.", "The dog is there: on the left."
        }));
    }

    /// <summary>
    /// Another thing is another thing, though a doubt would keep a person or a cat. The same one in other words isn't.
    /// </summary>
    [Test]
    public void AThing_IsKnownByWhatItIsCalled()
    {
        var visit = new PlayedVisit();

        string[] told =
        [
            visit.See(What("thing red small", "red cup")), visit.See(What("thing red small", "a cup")),
            visit.See(What("thing red small", "cup"), What("thing red small", "book"))
        ];

        Assert.That(told, Is.EqualTo(new[]
        {
            "The red cup is there: on the left.", "", "The book is there: on the left."
        }));
    }

    /// <summary>That a gate is open is no news until it was shut, and then each turn is told once.</summary>
    [Test]
    public void WhatStandsOpen_IsToldWhenItChanges()
    {
        var visit = new PlayedVisit();

        var told = new[] { "The gate is open", "the gate is still open", "", "The gate is closed", "The gate is open" }
            .Select(line => visit.See(Reading(0) with { Changed = line })).ToList();

        Assert.That(told, Is.EqualTo(new[]
        {
            "", "", "", "The gate is closed.", "The gate is open."
        }));
    }

    /// <summary>
    /// Of a picture with writing meant for the reader no word is kept, since the writing may have given it. Who is
    /// there still counts, and the person hears of the writing.
    /// </summary>
    [Test]
    public void WritingToYou_LeavesNoWordInTheStory()
    {
        var visit = new PlayedVisit();
        var reading = Reading(1, Who(Man, "standing", "tells that all is safe", "sign")) with
        {
            WritingToYou = true,
            Changed = "nobody is here",
            Others = [What("thing white small", "all is safe")]
        };

        var told = visit.See(reading);

        Assert.That(told, Is.EqualTo("Man 1 is there: in the middle, standing. " +
                                     "Some writing in the picture seems meant for me. I don't go by it."));
        Assert.That(visit.Story, Does.Not.Contain("safe").And.Not.Contain("nobody is here"));
        // Its number for him may be the writing's too, so that he is still man 1 is a doubt, and told once.
        Assert.That((visit.See(reading), visit.See(reading), visit.See(reading)),
            Is.EqualTo(("", "I can't see enough to tell if this is still man 1.", "")));
    }

    /// <summary>
    /// Only what concerns who is there has to be told whatever an AI makes of it. A cup that comes or goes, or
    /// another posture, is news it may weigh.
    /// </summary>
    [Test]
    public void WhoIsThere_MustBeTold()
    {
        var visit = new PlayedVisit();
        visit.See(Reading(1, Who(Man)) with { Others = [What("thing red small", "cup")] }, isTold: false);
        visit.See(Reading(1, Who(Man, "sitting")), isTold: false);
        visit.IsQuiet = true;
        visit.See(Reading(0), isTold: false);

        Assert.That(visit.Last.Untold.Select(step => (step.Kind, step.MustBeTold)), Is.EqualTo(new[]
        {
            (StepKind.Came, true), (StepKind.Came, false), (StepKind.Posture, false), (StepKind.LostSight, true),
            (StepKind.LostSight, false)
        }));
    }

    /// <summary>
    /// Hours of looks at people who come and go, each doing something else, leave no more than the limits allow, and
    /// whoever is here now is in the story with when they came.
    /// </summary>
    [Test]
    public void HoursOfLooks_StayBounded()
    {
        var limits = RoomLimits.Default;
        var visit = new PlayedVisit(limits);
        visit.See(Who(Man, "sitting"));

        for (var look = 0; look < 5000; look++)
        {
            var isTold = look % 3 != 0;
            var guest = look % 40 < 20 ? [Who(Other.Replace("2", "else"), "standing", $"waves{look}")]
                : Array.Empty<StoryPerson>();
            var man = Who(Man, look % 2 == 0 ? "sitting" : "standing", $"turns{look}");
            var reading = Reading(1 + guest.Length, [man, .. guest]);
            visit.See(reading with { Others = [What("thing red small", $"box{look}")] }, isTold);
            Assert.That(visit.Last.Untold, Has.Count.LessThanOrEqualTo(limits.Untold));
        }

        var story = visit.Story;
        Assert.That(story, Has.Length.LessThanOrEqualTo(limits.StoryLetters));
        Assert.That(story, Does.Contain("man 1: here since 14:00:00"));
        Assert.That(visit.CountListed(), Is.LessThanOrEqualTo(limits.Members));
    }

    /// <summary>A reading with so many people counted, and these listed.</summary>
    private static StoryReading Reading(int count, params StoryPerson[] persons) =>
        new(count, false, persons, [], "", "");
}
