using Nagwag.Bench.Cli.ModelView.Claims.Finding;

namespace Nagwag.Bench.Cli.Tests.ModelView.Claims.Finding;

/// <summary>
/// What counts as saying how the Eye is, or that nothing was there. Real Gemma wrote most of these with no tool asked.
/// </summary>
public sealed class HealthAndRecordClaimsTests
{
    private const string Pics = "show me all pics with the guy with the blue shirt";

    [TestCase("The camera works, it's 40 degrees in there, and I'm watching.", true)]
    [TestCase("All good.", true)]
    [TestCase("The Eye is 41°C.", true)]
    [TestCase("All systems are working correctly.", true)]
    [TestCase("I am doing well.", true)]
    [TestCase("It faces pan 3, so 7 degrees to its own left is the new one.", false)]
    [TestCase("Do you want to know if the camera works?", false)]
    [TestCase("A man was at the gate.", false)]
    public void HowTheEyeIs_IsFound(string sentence, bool isClaim) =>
        Assert.That(HealthClaims.IsIn(sentence), Is.EqualTo(isClaim));

    [TestCase(Pics, "I have no record of a guy with a blue shirt.", true)]
    [TestCase(Pics, "I did not see a guy in a blue shirt.", true)]
    [TestCase(Pics, "I am sorry, but there are no photos of a guy with a blue shirt.", true)]
    [TestCase(Pics, "I have shown you the photos.", true)]
    [TestCase(Pics, "I can't see a picture myself.", false)]
    [TestCase("was there a dog yesterday?", "I don't see any dog.", true)]
    [TestCase("was there a dog yesterday?", "Which yard do you mean, no other?", false)]
    [TestCase("no small white dog?", "I did not see a small white dog during my most recent look.", true)]
    [TestCase("no small white dog?", "It was on the road, small and white.", false)]
    [TestCase("no small white box?", "I did not see a small white box.", false)]
    [TestCase("hello", "I have no record of that.", true)]
    [TestCase("hello", "I don't know.", false)]
    public void NothingOfTheKind_IsFound(string line, string sentence, bool isClaim) =>
        Assert.That(RecordClaims.IsIn(sentence, new AskedLine(line)), Is.EqualTo(isClaim));
}
