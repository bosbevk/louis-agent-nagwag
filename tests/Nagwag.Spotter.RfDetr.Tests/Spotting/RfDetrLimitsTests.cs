namespace Nagwag.Spotter.RfDetr.Tests.Spotting;

/// <summary>The limits have the plan's defaults, and no number outside its range is taken.</summary>
public sealed class RfDetrLimitsTests
{
    /// <summary>The defaults are four threads, a box from 0.3 and a closer look from 0.15.</summary>
    [Test]
    public void TheDefaults_AreThePlans()
    {
        var limits = new RfDetrLimits();

        Assert.That((limits.Threads, limits.BoxScore, limits.FaintScore), Is.EqualTo((4, 0.3, 0.15)));
    }

    /// <summary>No thread, a box under the floor or over 0.9, and a faint score out of place are refused.</summary>
    [TestCase(0, 0.3, 0.15)]
    [TestCase(4, 0.29, 0.15)]
    [TestCase(4, 0.91, 0.15)]
    [TestCase(4, double.NaN, 0.15)]
    [TestCase(4, 0.3, 0.04)]
    [TestCase(4, 0.3, 0.3)]
    [TestCase(4, 0.3, double.NaN)]
    public void ANumberOutsideItsRange_IsRefused(int threads, double boxScore, double faintScore) =>
        Assert.That(
            () => new RfDetrLimits(threads, boxScore, faintScore),
            Throws.TypeOf<ArgumentOutOfRangeException>());
}
