using Nagwag.Bench.Cli.Tests.Telling;
using Nagwag.Packs.Watch.Telling.Kinds;

namespace Nagwag.Bench.Cli.Tests.Awake;

/// <summary>
/// What the AI that is woken says comes under the sensors' own line, which it never moves or changes, and an offer
/// stands only while nothing was said after it.
/// </summary>
public sealed class OfferLineTests
{
    private const string Offer = "18:00:00 The AI: A man sits at the desk. Want to see it? Type show me.";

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
        rig.Told.Say(Offer, offersPhoto: true);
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
}
