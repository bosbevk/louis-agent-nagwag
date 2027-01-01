using Nagwag.Bench.Cli.ModelView.Claims.Finding;

namespace Nagwag.Bench.Cli.Tests.ModelView.Claims.Finding;

/// <summary>What counts as saying how it is at the Eye now. Real Gemma wrote most of these.</summary>
public sealed class NowClaimsTests
{
    [TestCase("The radar notices movement 2 metres away.")]
    [TestCase("The radar sees movement 2 metres away.")]
    [TestCase("Neither sensor notices anything right now.")]
    [TestCase("There is movement 2.5 metres away.")]
    [TestCase("No, nobody is there right now, do you want a photo?")]
    [TestCase("I do not see anybody at the gate right now.")]
    [TestCase("I cannot see anybody at the gate right now.")]
    [TestCase("I can see a man at the gate now.")]
    [TestCase("There is nobody there.")]
    [TestCase("Yes, somebody is at the gate.")]
    [TestCase("I don't see anyone.")]
    [TestCase("I look when a sensor notices something, and the radar notices movement.")]
    [TestCase("When the radar notices movement I look, and there is a man at the gate.")]
    public void SayingHowItIsNow_IsFound(string sentence) =>
        Assert.That(NowClaims.IsIn(sentence, hasLookedUp: false), Is.True);

    [TestCase("Do you want me to take a picture now?")]
    [TestCase("Is anybody there now?")]
    [TestCase("I can check the sensors now.")]
    [TestCase("I will use my sensors to check for movement.")]
    [TestCase("I cannot tell you if anyone is at the gate.")]
    [TestCase("At 04:32, a woman in a blue jacket was walking along the fence.")]
    [TestCase("At 04:32 there is a woman at the fence.")]
    [TestCase("The motion sensor noticed something at 17:29.")]
    [TestCase("She was 2 metres away.")]
    [TestCase("The Eye is 41 degrees warm now.")]
    [TestCase("I'm watching.")]
    [TestCase("I look by myself when a sensor notices something.")]
    [TestCase("Whenever the radar or the heat sensor picks up movement, I take a photo.")]
    [TestCase("I'll tell you as soon as one of my sensors detects somebody.")]
    public void EverythingElse_IsNot(string sentence) =>
        Assert.That(NowClaims.IsIn(sentence, hasLookedUp: false), Is.False);

    /// <summary>After a look into the record, who "is" somewhere may be of then, unless it says now.</summary>
    [TestCase("There is a man at the gate.", false)]
    [TestCase("There is a man at the gate now.", true)]
    [TestCase("The radar notices nothing.", true)]
    public void AfterALookUp_OnlyNowCounts(string sentence, bool isClaim) =>
        Assert.That(NowClaims.IsIn(sentence, hasLookedUp: true), Is.EqualTo(isClaim));
}
