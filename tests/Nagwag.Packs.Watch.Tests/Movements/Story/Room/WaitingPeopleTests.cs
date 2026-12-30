using Nagwag.Packs.Watch.Reading.Story;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room;

/// <summary>
/// Somebody a reader called somebody else once has no number until the next clear photo. The person hears of them at
/// once, and whatever they did meanwhile stays with whoever they turn out to be.
/// </summary>
public sealed class WaitingPeopleTests
{
    private const string Man = "man hoodie black none boots 1";
    private const string SomebodyElse = "man hoodie black none boots else";
    private const string Came = "Man 1 is there: in the middle, standing.";
    private const string NotPlaced = "A man is there: in the middle, sitting. I can't tell yet if it's man 1.";
    private const string LostSight = "is no longer seen, and wasn't seen leaving.";

    /// <summary>He is man 1 after all: what he did without a number is in man 1's story, and nobody else is.</summary>
    [Test]
    public void WhoTurnsOutToBeKnown_KeepsOneStory()
    {
        var visit = new PlayedVisit();
        string[] told =
        [
            visit.See(Who(Man, "standing")),
            visit.See(Who(SomebodyElse, "sitting", "reads", "book")),
            visit.See(Who(Man, "sitting", "reads", "book")),
            visit.See(Who(Man, "sitting", "reads", "book"))
        ];

        Assert.Multiple(() =>
        {
            Assert.That(told, Is.EqualTo(new[]
            {
                Came,
                "A man is there: in the middle, sitting, reads, holds: book. I can't tell yet if it's man 1.",
                "The man I couldn't place looks like man 1.",
                ""
            }));
            Assert.That(visit.Story, Does.StartWith("""
                Last look, 14:00:09: 1 person.
                man 1: here since 14:00:00, last seen 14:00:09, in the middle, sitting, reads, holds: book
                - 14:00:00 is there: in the middle, standing
                - 14:00:03 is there: in the middle, sitting, reads, holds: book
                - 14:00:03 I can't tell yet if it's man 1
                - 14:00:06 looks like the man I couldn't place
                The person was told:
                """));
        });
    }

    /// <summary>He is new after two photos: he gets his number, and was there since the first of the two.</summary>
    [Test]
    public void WhoTurnsOutToBeNew_KeepsHisStory()
    {
        var visit = new PlayedVisit();
        visit.See(Who(Man, "standing"));
        string[] told =
        [
            visit.See(Who(SomebodyElse, "sitting")), visit.See(Who(SomebodyElse, "sitting")),
            visit.See(Who(SomebodyElse.Replace("else", "2"), "sitting"))
        ];

        Assert.Multiple(() =>
        {
            Assert.That(told, Is.EqualTo(new[]
                { NotPlaced, "The man I couldn't place is new: man 2.", $"Man 1 {LostSight}" }));
            Assert.That(visit.Story, Does.Contain("man 2: here since 14:00:03, last seen 14:00:09"));
            Assert.That(visit.Story, Does.Not.Contain("a man:"));
        });
    }

    /// <summary>One who goes unplaced is told of as gone, and so is the one he may have been.</summary>
    [Test]
    public void WhoGoesUnplaced_IsToldOfAsGone()
    {
        var visit = new PlayedVisit();
        visit.See(Who(Man, "standing"));
        visit.See(Who(SomebodyElse, "sitting"));

        Assert.That((visit.See(), visit.See()), Is.EqualTo(("", $"Man 1 {LostSight} A man {LostSight}")));
        Assert.That(visit.Story, Does.Contain("a man: gone, wasn't seen leaving, first seen 14:00:03"));
    }

    /// <summary>No telling worked, so all of it waits, in the order in which it happened.</summary>
    [Test]
    public void WhatWasNeverTold_StaysInOrder()
    {
        var visit = new PlayedVisit();
        visit.See(Reading(Who(Man, "standing")), isTold: false);
        visit.See(Reading(Who(SomebodyElse, "sitting")), isTold: false);

        var told = visit.See(Reading(Who(Man, "sitting")), isTold: false);

        Assert.That(told, Is.EqualTo($"{Came} {NotPlaced} The man I couldn't place looks like man 1."));
        Assert.That(visit.Last.Untold.Select(step => step.MustBeTold), Is.All.True);
    }

    private static StoryReading Reading(StoryPerson person) => new(1, false, [person], [], "", "");
}
