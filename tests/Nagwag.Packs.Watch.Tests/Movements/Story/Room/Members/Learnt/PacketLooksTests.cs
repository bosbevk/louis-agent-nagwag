using Nagwag.Packs.Watch.Reading.Doing;
using Nagwag.Packs.Watch.Reading.People.Details;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room.Members.Learnt;

/// <summary>What a packet says of somebody's looks fills what no look could tell, and nothing else.</summary>
public sealed class PacketLooksTests
{
    private const string Man = "man hoodie black none boots 1";
    private const string Woman = "woman dress red none sandals 2";

    private static readonly PersonDetails Seen = new(HairKind.ShortGreyHair, FaceKind.Glasses, AgeKind.Old);

    private readonly PlayedVisit _visit = new();

    /// <summary>The one at that spot gets what wasn't known, and keeps what a look told.</summary>
    [Test]
    public void WhatNoLookTold_IsFilledIn()
    {
        var adult = PersonDetails.NotSeen with { Age = AgeKind.Adult };
        _visit.See(Who(Man, spot: "left") with { Details = adult }, Who(Woman, spot: "right"));

        _visit.Learn(0, new DoingLooks(StorySpot.Left, Seen));

        var people = _visit.TakeScene().Scene.People;
        Assert.That(people.Select(one => one.Details),
            Is.EquivalentTo(new[] { Seen with { Age = AgeKind.Adult }, PersonDetails.NotSeen }));
    }

    /// <summary>It is left out when it may be of somebody else: two at one spot, or another spot or time.</summary>
    [TestCase("left", 0, 2)]
    [TestCase("right", 0, 1)]
    [TestCase("left", 5, 1)]
    [TestCase("left", -5, 1)]
    public void InDoubtWhoItIs_NothingIsFilledIn(string spot, int secondsLater, int looks)
    {
        _visit.See(Who(Man, spot: spot));

        _visit.Learn(secondsLater, [.. Enumerable.Repeat(new DoingLooks(StorySpot.Left, Seen), looks)]);

        Assert.That(_visit.TakeScene().Scene.People.Single().Details, Is.EqualTo(PersonDetails.NotSeen));
    }
}
