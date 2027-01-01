using Nagwag.Bench.Cli.Awake;
using Nagwag.Bench.Cli.Awake.Signs;
using Nagwag.Bench.Cli.Telling.Drawing;
using Nagwag.Bench.Cli.Tests.Telling;
using Nagwag.Bench.Cli.Typing;
using Nagwag.Packs.Watch.Movements.Waking.Signs;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Photos.Streaming;
using Nagwag.Packs.Watch.Reading.First;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Telling.Kinds;

namespace Nagwag.Bench.Cli.Tests.Awake.Signs;

/// <summary>
/// The lines that say the watching goes on: their words, and that they offer nothing, pile up nowhere and are no news.
/// </summary>
public sealed class SignWordsTests
{
    private const string Offer = "18:00  A man sits at the desk. Want to see it?";

    private static readonly SignOfLife Man = Sign(SignKind.StillLooking, PeopleSeen.One, Somebody(1, PersonWord.Man));

    /// <summary>Who is there is named by number, with the side they are on when every place is known.</summary>
    [TestCaseSource(nameof(Lines))]
    public void EachLine_HasItsWords(SignOfLife sign, string line) =>
        Assert.That(new SignWords(Clock).Write(sign, wasSomebodyThere: true)?.Words, Is.EqualTo(line));

    /// <summary>That it is quiet, or that nobody is there still, is no news to somebody who read of nobody.</summary>
    [TestCase(SignKind.SensorsQuiet, PeopleSeen.None, false)]
    [TestCase(SignKind.SensorsQuiet, PeopleSeen.One, true)]
    [TestCase(SignKind.StillLooking, PeopleSeen.None, true)]
    public void WhatIsNoNews_HasNoLine(SignKind kind, PeopleSeen people, bool wasSomebodyThere) =>
        Assert.That(new SignWords(Clock).Write(Sign(kind, people), wasSomebodyThere), Is.Null);

    private static TimeProvider Clock => new ToldLinesRigClock();

    private static IEnumerable<TestCaseData> Lines()
    {
        var man = Somebody(1, PersonWord.Man);
        var woman = Somebody(2, PersonWord.Woman);
        var many = PeopleSeen.MoreThanOne;
        yield return new(Sign(SignKind.StillLooking, many, man with { Place = FirstPlace.Left },
                woman with { Place = FirstPlace.Right }),
            "18:00:00  I looked: man 1, on the left; woman 2, on the right.");
        yield return new(Sign(SignKind.StillLooking, PeopleSeen.One, man with { Place = FirstPlace.Right }),
            "18:00:00  I looked: man 1, on the right.");
        yield return new(Sign(SignKind.StillLooking, many, man, woman),
            "18:00:00  I looked: man 1 and woman 2.");
        yield return new(Sign(SignKind.StillLooking, PeopleSeen.One, man),
            "18:00:00  I looked: man 1.");
        yield return new(Sign(SignKind.StillLooking, many),
            "18:00:00  I looked: more than one person.");
        yield return new(Sign(SignKind.StillLooking, PeopleSeen.CannotTell),
            "18:00:00  I looked: I can't tell from the photo whether anybody is there.");
        yield return new(Sign(SignKind.StillCannotSee, PeopleSeen.CannotTell),
            "18:00:00  I still can't see. I'm trying again.");
        var alike = man with { Person = man.Person with { IsUnsure = true } };
        yield return new(Sign(SignKind.StillLooking, PeopleSeen.One,
                alike with { Place = FirstPlace.Right, Landmark = "at the desk" }),
            "18:00:00  I looked: somebody who looks like man 1, at the desk on the right.");
        yield return new(Sign(SignKind.StillLooking, PeopleSeen.One, alike with { Landmark = "at the desk" }),
            "18:00:00  I looked: somebody who looks like man 1, at the desk.");
        yield return new(Sign(SignKind.StillLooking, PeopleSeen.One, alike with { Place = FirstPlace.Right }),
            "18:00:00  I looked: somebody who looks like man 1, on the right.");
        var nameless = man with { Person = man.Person with { Number = null } };
        yield return new(Sign(SignKind.StillLooking, PeopleSeen.One, nameless),
            "18:00:00  I looked: a man I can't place yet.");
        yield return new(Sign(SignKind.SensorsQuiet, PeopleSeen.None),
            "18:00  It is quiet again. Nobody came back.");
        yield return new(Sign(SignKind.QuietAgain, PeopleSeen.None),
            "18:00  It is quiet again. Nobody came back.");
        yield return new(Sign(SignKind.StillThere, PeopleSeen.One) with { Words = "They are still there." },
            "18:00:00  They are still there.");
    }

    /// <summary>
    /// A sign offers no photo and takes no offer's place, and while it can't be seen the next one takes its place.
    /// </summary>
    [Test]
    public async Task ASign_KeepsTheOffer_AndReplacesAnUnshownOne()
    {
        await using var rig = new ToldLinesRig();
        rig.Told.Say(Offer, new ShownOffer(Guid.NewGuid(), ToldLinesRig.Began));
        await rig.UntilSaidAsync(Offer);
        rig.Screen.Hold();

        rig.Told.SayPassing("Still looking.");
        rig.Told.SayPassing("The sensors are quiet now.");

        await rig.UntilSaidAsync(Offer, "The sensors are quiet now.");
        Assert.That(rig.Told.IsOfferStanding, Is.True);
    }

    /// <summary>Quiet puts its answer where an unshown sign stood.</summary>
    [Test]
    public async Task Quiet_TakesTheUnshownSignAway()
    {
        await using var rig = new ToldLinesRig();
        rig.Screen.Hold();
        rig.Told.SayPassing("Still looking.");
        await rig.UntilSaidAsync("Still looking.");

        rig.Told.Quiet();

        Assert.That(rig.Screen.Texts, Has.Count.EqualTo(1).And.None.EqualTo("Still looking."));
    }

    /// <summary>The AI the person talks to gets no sign as news.</summary>
    [Test]
    public void ASign_IsNoNewsForTheAi()
    {
        var notes = new WatchNotes(Clock);
        var said = new List<string>();
        var host = new AwakeHost(null!, (_, _, _, _) => { }, _ => { }, text => said.Add(text.Words), Clock, notes);

        host.TellSign(Man);

        Assert.Multiple(() =>
        {
            Assert.That(said, Is.EqualTo((string[])["18:00:00  I looked: the man."]));
            Assert.That(notes.TakeNew().Notes, Is.Empty);
        });
    }

    /// <summary>
    /// Why the watch goes on with single photos is said in words a person can use, on a line like that of a loss.
    /// </summary>
    [TestCase(StreamTrouble.TooWarm, "The Eye's camera is too warm for a photo every half second.")]
    [TestCase(StreamTrouble.NotOffered,
        "This Eye doesn't take a photo every half second, or that is switched off on it.")]
    [TestCase(StreamTrouble.OlderEye,
        "The Eye's program is older than mine, so I can't read its photos of every half second. Update the Eye.")]
    [TestCase(StreamTrouble.OneSensorUsedUp,
        "Only one sensor notices movement, and the 15 minutes of fast photos for this hour are used up.")]
    [TestCase(StreamTrouble.NotAllowed, "The Eye doesn't allow a photo every half second now.")]
    [TestCase(StreamTrouble.EyeLost, "I can't get the Eye's photos of every half second.")]
    public void SinglePhotos_AreTold(StreamTrouble why, string begins)
    {
        var said = new List<(string, ChatVoice)>();
        var host = new AwakeHost(null!, (text, _, _, _) => said.Add((text.Words, text.Voice)), _ => { }, _ => { },
            Clock, new WatchNotes(Clock));

        host.TellSingles(why);

        Assert.That(said, Is.EqualTo(new[]
        {
            ($"18:00:00  {begins} I go on with single photos.", ChatVoice.Wrong)
        }));
    }

    private static PersonInSight Somebody(int number, PersonWord word) => new(
        new SeenPerson(number, word, new PersonLooks(default, default, default, default, default), IsAgain: false),
        Place: null);

    private static SignOfLife Sign(SignKind kind, PeopleSeen people, params PersonInSight[] who) =>
        new(kind, ToldLinesRig.Began, ToldLinesRig.Began.AddMinutes(-1), people, who);

    /// <summary>Six in the evening, in a place whose time is UTC.</summary>
    private sealed class ToldLinesRigClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => ToldLinesRig.Began;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
