using System.Globalization;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room.Crowds;

/// <summary>
/// Of more than three people the person reads one number, and nothing of each of them. Only a warning still names one.
/// </summary>
public sealed class CrowdTests
{
    private const string Eleven = "I see about 11 people, most of them in the middle.";

    /// <summary>One line has the number and where most of them are, and no word of any of them.</summary>
    [Test]
    public void ManyPeople_AreOneLine() => Assert.That(new PlayedVisit().Tell(Crowd(11)), Is.EqualTo(Eleven));

    /// <summary>Three are told of one by one, and four are not.</summary>
    [TestCase(3, "Three people are waiting in the middle.")]
    [TestCase(4, "I see about 4 people, most of them in the middle.")]
    public void MoreThanThree_AreACrowd(int people, string begins) =>
        Assert.That(new PlayedVisit().Tell(Crowd(people)), Does.StartWith(begins));

    /// <summary>Without a place that more than half of them are in, none is told.</summary>
    [Test]
    public void SpreadOut_HaveNoPlace()
    {
        var onTheLeft = Crowd(2).Cast<StoryPerson>().Select(one => one with { Spot = StorySpot.Left });
        object[] people = [.. Crowd(2), .. onTheLeft];

        Assert.That(new PlayedVisit().Tell(people), Is.EqualTo("I see about 4 people."));
    }

    /// <summary>The number is told again only once it has grown by three, and never because it fell.</summary>
    [Test]
    public void TheNumber_IsToldAgainOnceItGrewByThree()
    {
        var visit = new PlayedVisit();
        string[] told = [.. new[] { 8, 10, 6, 10, 11, 13 }.Select(people => visit.Tell(Crowd(people)))];

        Assert.That(told, Is.EqualTo(new[]
        {
            "I see about 8 people, most of them in the middle.", "", "", "", Eleven, ""
        }));
    }

    /// <summary>A count alone makes a crowd as well, and is no second number behind the list.</summary>
    [Test]
    public void MoreCountedThanListed_IsOneNumber()
    {
        var visit = new PlayedVisit();
        visit.See(Counted(11, 7));

        Assert.That(visit.InTheChat, Is.EqualTo(Eleven));
    }

    /// <summary>A place that only a few of those counted are in is not where most of them are.</summary>
    [Test]
    public void AFewListed_SayNothingOfTheMost()
    {
        var visit = new PlayedVisit();
        visit.See(Counted(11, 2));

        Assert.That(visit.InTheChat, Is.EqualTo("I see about 11 people."));
    }

    /// <summary>Who is who in it is never in doubt for the person.</summary>
    [Test]
    public void WhoIsWho_IsNotToldOfACrowd()
    {
        var visit = new PlayedVisit();
        visit.See(Crowd(6));

        visit.See([
            .. Enumerable.Range(0, 6)
                .Select(_ => Who("person cannot_tell cannot_tell cannot_tell cannot_tell ?"))
        ]);

        Assert.That((visit.InTheChat, visit.Last.Untold.Count(step => step.IsOfAPerson)), Is.EqualTo(("", 0)));
    }

    /// <summary>Somebody with a weapon is told of at once, whoever else is there.</summary>
    [Test]
    public void AWarning_IsStillTold()
    {
        var visit = new PlayedVisit();
        visit.See(Crowd(6));

        visit.See([.. Crowd(5), Who("man jacket red none boots else", "standing", "waits", "a knife")]);

        Assert.That(visit.InTheChat, Does.Contain("knife").And.Not.Contain("people"));
        Assert.That(visit.Last.Untold.Where(step => step.IsOfAPerson).Select(step => step.Kind),
            Is.EqualTo(new[] { StepKind.HasAWeapon }));
    }

    /// <summary>The Manager gets the number and nobody by themselves, so it has nobody to tell of.</summary>
    [Test]
    public void TheScene_HasTheNumberAlone()
    {
        var visit = new PlayedVisit();
        visit.See(Crowd(11));

        Assert.That(visit.Scene, Does.Contain("about 11 people").And.Not.Contain("hoodie").And.Not.Contain("P1"));
        Assert.That(visit.TakeScene().Scene.People, Is.Empty);
    }

    /// <summary>That they are still there is said once, without a list.</summary>
    [Test]
    public void StillThere_IsSaidOnceOfThemAll()
    {
        var visit = new PlayedVisit();
        visit.See(Crowd(6));

        Assert.That((visit.TakeStillThere(), visit.TakeStillThere()), Is.EqualTo(("They are still there.", "")));
    }

    /// <summary>One look with few of them may have miscounted, and after two it is no crowd any more.</summary>
    [Test]
    public void AfterTwoLooksWithFew_ItIsOver()
    {
        var visit = new PlayedVisit();
        visit.See(Crowd(6));

        visit.See(Crowd(2));
        var crowd = visit.Last.CrowdOf;
        visit.See(Crowd(2));

        Assert.That((crowd, visit.Last.CrowdOf, visit.InTheChat), Is.EqualTo(((int?)2, (int?)null, "")));
    }

    /// <summary>So many people in the middle, each with their own number on the list that goes along.</summary>
    internal static object[] Crowd(int people) =>
    [
        .. Enumerable.Range(1, people).Select(number => Who(string.Create(CultureInfo.InvariantCulture,
            $"man hoodie black none boots {number}"), "standing", "waits"))
    ];

    private static StoryReading Counted(int count, int listed) =>
        new(count, false, [.. Crowd(listed).Cast<StoryPerson>()], [], "", "");
}
