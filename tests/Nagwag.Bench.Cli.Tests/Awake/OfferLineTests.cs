using Nagwag.Bench.Cli.Tests.Telling;
using Nagwag.Bench.Cli.Typing;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Telling.Kinds;

namespace Nagwag.Bench.Cli.Tests.Awake;

/// <summary>
/// What the AI that is woken says comes under the sensors' own line, which it never moves or changes, and an offer
/// stands only while nothing was said after it.
/// </summary>
public sealed class OfferLineTests
{
    private const string Offer = "18:00  A man sits at the desk. Want to see it?";

    private static readonly ShownOffer Offered = new(Guid.NewGuid(), ToldLinesRig.Began);

    /// <summary>
    /// A yes means the newest offer the screen took: a newer one that still waits for the screen isn't it, and what
    /// is said after an offer leaves it the one.
    /// </summary>
    [Test]
    public async Task TheOffer_IsTheNewestOneTheScreenTook()
    {
        await using var rig = new ToldLinesRig();
        var newer = new ShownOffer(Guid.NewGuid(), ToldLinesRig.Began.AddMinutes(1));
        rig.Told.Say(Offer, Offered);
        await rig.UntilSaidAsync(Offer);
        rig.Screen.Block();

        rig.Told.Say("18:01  Man 1 waves. Want to see it?", newer);
        await Task.Delay(TimeSpan.FromMilliseconds(100));
        var whileItWaits = rig.Told.Offer;
        rig.Screen.Unblock();
        rig.Told.SayBeside("Here it is with the marks.");
        await rig.UntilSaidAsync(Offer, "18:01  Man 1 waves. Want to see it?", "Here it is with the marks.");

        Assert.That((whileItWaits, rig.Told.Offer), Is.EqualTo((Offered, newer)));
    }

    /// <summary>
    /// The sensors' line stays as it was said, also while both wait on the screen. An offer is the last thing said
    /// until another line comes, or a line of the person's goes to the AI.
    /// </summary>
    [Test]
    public async Task AnOffer_StandsUnderTheSensorsLine_UntilMoreIsSaid([Values] bool isAnotherLine)
    {
        await using var rig = new ToldLinesRig();
        rig.Screen.Hold();
        rig.Tell(EyeNews.RadarNoticed);
        rig.Told.Say(Offer, Offered);
        await rig.UntilSaidAsync("18:00:00 The radar noticed something.", Offer);
        Assert.That(() => rig.Told.IsOfferLast, Is.True.After(5000, 5));

        if (isAnotherLine)
        {
            rig.Told.SayEyeIsAway();
            Assert.That(() => rig.Screen.Texts.Count, Is.EqualTo(3).After(5000, 5));
        }
        else rig.Told.ForgetOffer();

        Assert.That(rig.Told.IsOfferLast, Is.False);
        Assert.That(rig.Screen.Texts.Take(2),
            Is.EqualTo((string[])["18:00:00 The radar noticed something.", Offer]));
    }

    /// <summary>A line said beside an offer leaves it standing, so a yes after it still means that offer.</summary>
    [Test]
    public async Task ALineBesideAnOffer_LeavesItStanding()
    {
        await using var rig = new ToldLinesRig();
        rig.Told.Say(Offer, Offered);
        rig.Told.SayBeside("Here it is with the marks.");

        await rig.UntilSaidAsync(Offer, "Here it is with the marks.");
        Assert.That(() => rig.Told.IsOfferLast, Is.True.After(5000, 5));
    }

    /// <summary>
    /// The log calls only a failure that nobody can say what moved. That he sees again, can look again or is near the
    /// day's most has a name of its own.
    /// </summary>
    [TestCase(NoLook.EyeAway, "why nobody can say what moved")]
    [TestCase(NoLook.SeesAgain, "that he can see again")]
    [TestCase(NoLook.CreditBack, "that he can look again")]
    [TestCase(NoLook.DayNearlyFull, "that the day's most is nearly used up")]
    public async Task ALineWithAReason_IsLoggedByWhatItSays(NoLook why, string kind)
    {
        await using var rig = new ToldLinesRig();
        rig.Told.Say(Offer, offer: null, new AwakeNews(ToldLinesRig.Began, Said: null, why));
        await rig.UntilLoggedAsync(1);

        Assert.That(rig.Log.Single(), Is.EqualTo(
            $"Information: A line of the watchman's reached the screen: {kind}, of the movement of " +
            "2027-01-10T18:00:00.000Z. Its photo: none."));
    }

    /// <summary>
    /// A line of the watchman's is written in the log once the screen has taken it, by its kind and times alone.
    /// </summary>
    [Test]
    public async Task ALineThatReachesTheScreen_IsLoggedThen_WithoutItsWords()
    {
        await using var rig = new ToldLinesRig();
        var news = new AwakeNews(ToldLinesRig.Began, "A man sits at the desk.", Why: null,
            PhotoAt: ToldLinesRig.Began.AddSeconds(150));
        rig.Screen.Block();

        rig.Told.Say(Offer, Offered, news);
        await Task.Delay(TimeSpan.FromMilliseconds(100));
        Assert.That(rig.Log, Is.Empty, "nothing reached the screen yet");
        rig.Screen.Unblock();
        await rig.UntilLoggedAsync(1);

        Assert.That(rig.Log.Single(), Is.EqualTo(
            "Information: A line of the watchman's reached the screen: what the AI said, of the movement of " +
            "2027-01-10T18:00:00.000Z. Its photo: 2027-01-10T18:02:30.000Z."));
    }
}
