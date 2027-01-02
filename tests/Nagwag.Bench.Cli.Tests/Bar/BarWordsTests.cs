using Nagwag.Bench.Cli.Bar;

namespace Nagwag.Bench.Cli.Tests.Bar;

/// <summary>What the bar says of the photos, and what it leaves out first in a narrow window.</summary>
public sealed class BarWordsTests
{
    private const string Spent = "Spent: R0,42";

    /// <summary>The bar's words for each way the photos can fare, in a wide window.</summary>
    [TestCase(0, 0, null, false, "Spent: R0,42")]
    [TestCase(10, 0, null, false, "Spent: R0,42 · Photos: 10, none lost")]
    [TestCase(10, 3, "network", false, "Spent: R0,42 · Photos lost: 3 of 10, 70% success (network)")]
    [TestCase(10, 3, null, false, "Spent: R0,42 · Photos lost: 3 of 10, 70% success")]
    [TestCase(10, 3, "network", true, "Spent: R0,42 · Photos may be missing")]
    [TestCase(0, 0, null, true, "Spent: R0,42 · Photos may be missing")]
    public void ThePhotos_AreToldAsTheyFared(int taken, int lost, string? reason, bool isUnknown, string words) =>
        Assert.That(BarWords.Write(Spent, new PhotoTally(taken, lost, reason, isUnknown), 120), Is.EqualTo(words));

    /// <summary>
    /// How many were kept but not looked at stands behind the rest, and is the first to go in a narrow window.
    /// </summary>
    [TestCase(155, 0, 48, 120, "Spent: R0,42 · Photos: 155, none lost, 48 not looked at")]
    [TestCase(155, 0, 48, 55, "Spent: R0,42 · Photos: 155, none lost")]
    [TestCase(155, 0, 0, 120, "Spent: R0,42 · Photos: 155, none lost")]
    [TestCase(10, 3, 2, 120, "Spent: R0,42 · Photos lost: 3 of 10, 70% success (network), 2 not looked at")]
    [TestCase(10, 3, 2, 70, "Spent: R0,42 · Photos lost: 3 of 10, 70% success (network)")]
    public void PhotosNotLookedAt_StandBehindTheRest(int taken, int lost, int notLooked, int width, string words)
    {
        var photos = new PhotoTally(taken, lost, lost > 0 ? "network" : null, false) { NotLooked = notLooked };

        Assert.That(BarWords.Write(Spent, photos, width), Is.EqualTo(words));
    }

    /// <summary>The percentage is rounded down, so one lost photo never reads as all of them there.</summary>
    [TestCase(1000, 1, "99%")]
    [TestCase(3, 1, "66%")]
    [TestCase(2, 2, "0%")]
    public void ThePercentage_IsRoundedDown(int taken, int lost, string percent) =>
        Assert.That(BarWords.Write(Spent, new PhotoTally(taken, lost, "network", false), 120),
            Does.Contain($", {percent} success"));

    /// <summary>
    /// The reason goes first, then the percentage, then the photos, and the amount always stays. A line needs one cell
    /// more than its letters, as the chat draws it.
    /// </summary>
    [TestCase(59, "Spent: R0,42 · Photos lost: 3 of 10, 70% success (network)")]
    [TestCase(58, "Spent: R0,42 · Photos lost: 3 of 10, 70% success")]
    [TestCase(48, "Spent: R0,42 · Photos lost: 3 of 10")]
    [TestCase(35, "Spent: R0,42")]
    [TestCase(5, "Spent: R0,42")]
    public void ANarrowWindow_LosesTheReasonFirst(int width, string words) =>
        Assert.That(BarWords.Write(Spent, new PhotoTally(10, 3, "network", false), width), Is.EqualTo(words));
}
