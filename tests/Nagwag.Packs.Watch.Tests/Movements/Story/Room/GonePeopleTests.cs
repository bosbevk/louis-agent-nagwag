using Nagwag.Packs.Watch.Reading.Story;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room;

/// <summary>
/// When somebody is told of as gone. A reader misses somebody half hidden at any size of photo, so one reading without
/// them is never enough by itself.
/// </summary>
public sealed class GonePeopleTests
{
    private const string Man = "man hoodie black none boots 1";
    private const string Woman = "woman shirt red cap sandals 2";
    private const string Gone = "Man 1 is no longer seen, and wasn't seen leaving.";

    /// <summary>A photo nobody could make out.</summary>
    private static readonly StoryReading Unreadable = new(null, false, [], [], "", "it is too dark");

    /// <summary>
    /// One reading leaves him out and the next has him again, so nothing is said of it: not that he went, nor that he
    /// is back or may be another.
    /// </summary>
    [Test]
    public void WhoIsMissedOnce_IsNeitherGoneNorBack()
    {
        var visit = new PlayedVisit();
        visit.See(Who(Man));

        string[] told = [visit.See(), visit.See(Who(Man)), visit.See(), visit.See(Who(Man))];

        Assert.That(told, Has.All.Empty);
    }

    /// <summary>An AI that reads the story knows that he isn't gone, though the last look counted nobody.</summary>
    [Test]
    public void TheStory_SaysOfWhoIsMissed_ThatTheyMayStillBeThere()
    {
        var visit = new PlayedVisit();
        visit.See(Who(Man));
        const string missed = "not seen in the last look, which doesn't say that they have gone";
        var before = visit.Story;

        visit.See();

        Assert.That((before.Contains(missed), visit.Story.Contains(missed)), Is.EqualTo((false, true)));
    }

    /// <summary>
    /// Two readings in a row without him do it. A photo between them that can't be read counts neither for nor against.
    /// </summary>
    [Test]
    public void TwoReadingsWithoutThem_AreEnough([Values] bool withOneUnread)
    {
        var visit = new PlayedVisit();
        visit.See(Who(Man));

        var first = visit.See();
        var missed = visit.MissesSomebody;
        var between = withOneUnread ? visit.See(Unreadable) : "";
        var second = visit.See();

        Assert.That((first, missed, between, second, visit.MissesSomebody), Is.EqualTo(("", true, "", Gone, false)));
    }

    /// <summary>
    /// With every sensor quiet one reading is enough, also one of a moment before they went quiet, whatever this photo
    /// shows.
    /// </summary>
    [Test]
    public void OneReadingAndQuietSensors_AreEnough([Values] bool wasMissedBefore)
    {
        var visit = new PlayedVisit();
        visit.See(Who(Man));
        if (wasMissedBefore) visit.See();
        visit.IsQuiet = true;

        Assert.That(visit.See(wasMissedBefore ? Unreadable : Nobody), Is.EqualTo(Gone));
    }

    /// <summary>Quiet sensors alone take nobody away: somebody who sits still is still there.</summary>
    [Test]
    public void QuietSensorsAlone_TakeNobodyAway()
    {
        var visit = new PlayedVisit();
        visit.See(Who(Man));
        visit.IsQuiet = true;

        Assert.That((visit.See(Unreadable), visit.See(Who(Man))), Is.EqualTo(("", "")));
    }

    /// <summary>Nothing is told of whoever stays while the other one is missed, and no count is told anew.</summary>
    [Test]
    public void OneOfTwoWhoIsMissed_ChangesNothingForTheOther()
    {
        var visit = new PlayedVisit();
        visit.See(Who(Man), Who(Woman));

        string[] told =
        [
            visit.See(Who(Woman)), visit.See(new StoryReading(2, false, [Who(Woman)], [], "", "")),
            visit.See(Who(Man), Who(Woman)), visit.See(Who(Woman)), visit.See(Who(Woman))
        ];

        Assert.That(told, Is.EqualTo(new[] { "", "", "", "", Gone }));
    }

    /// <summary>
    /// Somebody without a number yet who is missed once is still that one when they are seen again, and gets their
    /// number then. The one they weren't is missed for the second time.
    /// </summary>
    [Test]
    public void WhoWaitsForANumberAndIsMissed_IsTheSameOneAfterIt()
    {
        var visit = new PlayedVisit();
        visit.See(Who(Man));
        var somebodyElse = Who("man hoodie black none boots else");
        visit.See(somebodyElse);

        Assert.That((visit.See(), visit.See(somebodyElse)),
            Is.EqualTo(("", $"The man I couldn't place is new: man 2. {Gone}")));
    }

    /// <summary>A clear photo of nobody.</summary>
    private static readonly StoryReading Nobody = new(0, false, [], [], "", "");
}
