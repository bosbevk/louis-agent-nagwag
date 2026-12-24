namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Bounds;

/// <summary>
/// Once a case couldn't leave a part stopped and free, no later case of the run may drive that part. The other parts
/// aren't touched by it.
/// </summary>
[Category("Integration")]
public sealed class SpentPartsTests
{
    /// <summary>
    /// What goes wrong after the first reason mostly follows from it, so the first one is what a person has to read.
    /// </summary>
    [Test]
    public void ASpentPart_StaysSpentWithItsFirstReason_AndNoOtherPartIs()
    {
        var spent = new SpentParts();

        spent.Mark(BenchPart.Camera, SpentReason.StopFailed, "case-1");
        spent.Mark(BenchPart.Camera, SpentReason.HeldAfterCase, "case-2");

        Assert.Multiple(() =>
        {
            Assert.That(spent.ReasonFor(BenchPart.Camera),
                Is.EqualTo(new SpentParts.FirstReason(SpentReason.StopFailed, "case-1")));
            Assert.That(spent.ReasonFor(BenchPart.Presence), Is.Null, "a part nobody marked");
        });
    }
}
