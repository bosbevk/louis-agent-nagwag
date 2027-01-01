using Nagwag.Packs.Watch.Movements.Waking.Taking;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room.Doubts;

/// <summary>
/// A photo taken before the camera settled on the light shows who is there, but its colours may be wrong. So it never
/// has anybody doubted or told of in other clothes, neither by itself nor by what is remembered of it.
/// </summary>
public sealed class UnsettledLightTests
{
    private const string Blue = "man shirt blue none boots 1";
    private const string Red = "man jacket red none boots 1";
    private const string White = "man overall white none boots 1";

    /// <summary>Somebody who is there looks otherwise in such a photo, whatever the reader makes of that.</summary>
    [TestCase(Red)]
    [TestCase("man jacket red none boots else")]
    [TestCase("woman dress red cap sandals else")]
    [TestCase("person cannot_tell cannot_tell cannot_tell cannot_tell ?")]
    public void OtherClothesInIt_AreNoDoubt(string unsettled)
    {
        var visit = new PlayedVisit();
        visit.See(Who(Blue));

        string[] told = [visit.See(Unsettled(unsettled)), visit.See(Who(Blue))];

        Assert.That(told, Is.EqualTo(new[] { "", "" }));
        Assert.That(visit.Last.People.Single().Number, Is.EqualTo(1));
    }

    /// <summary>Somebody first seen in it is told of at once, and is known by how the next photo shows them.</summary>
    [Test]
    public void SomebodyFirstSeenInIt_IsKnownByTheNextPhoto()
    {
        var visit = new PlayedVisit();

        var came = visit.See(Unsettled(Red));
        var settled = visit.See(Who(Blue));
        var other = visit.See(Who(Red));

        Assert.Multiple(() =>
        {
            Assert.That(came, Does.Contain("Man 1"));
            Assert.That(settled, Is.Empty);
            Assert.That(other, Is.EqualTo("Man 1 wears a red jacket now, not a blue shirt. It may be somebody else."));
        });
    }

    /// <summary>
    /// The reader isn't told of clothes that only such a photo showed, or it would hold them against them.
    /// </summary>
    [Test]
    public void ItsClothes_GoOnNoList()
    {
        var visit = new PlayedVisit();
        visit.See(Unsettled(Red));
        var after = visit.CountPeopleListed();
        visit.See(Who(Blue));

        Assert.That((after, visit.CountPeopleListed()), Is.EqualTo((0, 1)));
    }

    /// <summary>
    /// A true doubt after it names the clothes of the last photo in settled light, not those of this one.
    /// </summary>
    [Test]
    public void ALaterDoubt_IsNotHeldAgainstIt()
    {
        var visit = new PlayedVisit();
        visit.See(Who(Blue));
        visit.See(Unsettled(White));

        Assert.That(visit.See(Who(Red)),
            Is.EqualTo("Man 1 wears a red jacket now, not a blue shirt. It may be somebody else."));
    }

    /// <summary>It doesn't take back a doubt that a photo in settled light left.</summary>
    [Test]
    public void ADoubtOfBefore_StaysOpen()
    {
        var visit = new PlayedVisit();
        visit.See(Who(Blue));
        visit.See(Who(Red));

        visit.See(Unsettled(Blue));

        Assert.That(visit.See(Who(White)), Is.Not.Empty);
    }

    /// <summary>
    /// The watch's own look goes by what the Eye said of the photo's light, since no reader can tell.
    /// </summary>
    [Test]
    public async Task TheWatchsLook_GoesByTheLightOfItsPhoto([Values] bool isUnsettled)
    {
        await using var rig = new FollowRig();
        var photo = new EyePhoto(rig.Camera.Still, "");
        var story = rig.Story;
        story.Take(AskedOf(photo, Blue), isQuiet: false);

        var look = story.Take(AskedOf(photo with { IsLightUnsettled = isUnsettled }, Red), isQuiet: false);

        Assert.That(look.InRoom.People.Single().IsUnsure, Is.EqualTo(!isUnsettled));
    }

    private static AskedPhoto AskedOf(EyePhoto photo, string looks) => new(photo, DateTimeOffset.UnixEpoch, [], [],
        new StoryReading(1, false, [Who(looks)], [], "", ""), Skipped: 0);

    /// <summary>A look at one person in a light that hadn't settled.</summary>
    private static StoryReading Unsettled(string looks) =>
        new(1, false, [Who(looks)], [], "", "") { IsLightUnsettled = true };
}
