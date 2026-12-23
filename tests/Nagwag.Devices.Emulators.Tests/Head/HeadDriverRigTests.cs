using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Emulators.Tests.Camera.Rigs;

namespace Nagwag.Devices.Emulators.Tests.Head;

/// <summary>
/// The head's rig is ready as soon as it is made, though its driver needs time to go by before it is.
/// </summary>
public sealed class HeadDriverRigTests
{
    /// <summary>How long, in real time, making a rig may take. One that works never comes near it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>
    /// A new rig's head is ready with nobody moving its clock, and the clock says the power had its time to settle and
    /// the head was then watched until it was steady.
    /// </summary>
    [Test]
    public async Task HeadDriverRig_QualifiesThroughThePump()
    {
        // On a thread of its own, since a rig that left its clock still would never be made.
        await using var rig = await Task.Run(() => new HeadDriverRig()).WaitAsync(Patience);

        var health = await rig.Mount.CheckHealthAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(health,
                Is.EqualTo(new[] { PartHealth.Ok(DevicePart.HeadPosition), PartHealth.Ok(DevicePart.ServoSupply) }));
            Assert.That(rig.Clock.GetUtcNow() - rig.Clock.Start,
                Is.GreaterThanOrEqualTo(HeadLimits.Provisional.SupplySettleTime + HeadLimits.Provisional.SteadyTime));
        });
    }
}
