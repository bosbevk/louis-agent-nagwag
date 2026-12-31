using Nagwag.Spotter.RfDetr.Faint;
using Nagwag.Spotter.RfDetr.Pieces;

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
        Assert.That(limits.Join, Is.EqualTo(new JoinLimits(0.01, 0.5, 0.5, 0.8, 0.8)));
        Assert.That(limits.Still, Is.EqualTo(new StillLimits(0.8, TimeSpan.FromMinutes(10), 50)));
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

    /// <summary>Nothing may join more, or stay quiet longer, than the defaults do, or somebody could be lost.</summary>
    [Test]
    public void NoNumber_MayLoseSomebodyMoreEasily()
    {
        Assert.Multiple(() =>
        {
            Refuses(() => new JoinLimits(cutEdge: 0.02));
            Refuses(() => new JoinLimits(cutCovered: 0.49));
            Refuses(() => new JoinLimits(sameAcrossRuns: 0.49));
            Refuses(() => new JoinLimits(sameInOneRun: 0.79));
            Refuses(() => new JoinLimits(sameAsPerson: 0.79));
            Refuses(() => new JoinLimits(sameAcrossRuns: double.NaN));
            Refuses(() => new StillLimits(same: 0.79));
            Refuses(() => new StillLimits(forgottenAfter: TimeSpan.FromMinutes(11)));
            Refuses(() => new StillLimits(most: 51));
            Refuses(() => new StillLimits(most: 0));
        });

        static void Refuses(Func<object> make) =>
            Assert.That(() => make(), Throws.TypeOf<ArgumentOutOfRangeException>());
    }
}
