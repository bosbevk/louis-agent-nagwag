using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Hardware.Supply;
using Nagwag.Devices.Drivers.Motors.Loop.Supply;
using Nagwag.Devices.Drivers.Motors.Notes;

namespace Nagwag.Devices.Drivers.Tests.Motors.Loop.Supply;

/// <summary>
/// The start's check of the switch, one look at a time, over wires that can let time go by inside a look. What a whole
/// start makes of it is in <see cref="SupplyCheckTests"/>.
/// </summary>
public sealed class SupplyProofTests
{
    private static readonly HeadLimits Limits = HeadLimits.Provisional;

    /// <summary>
    /// A look that still saw the power says so of the moment it began, so a pause right after it makes no good switch
    /// look stuck. One that is really stuck is found by the next look.
    /// </summary>
    [Test]
    public void APauseAfterALookThatSawThePower_FailsOnlyAStuckSwitch([Values] bool isStuck)
    {
        var clock = new FakeTimeProvider();
        var wires = new Wires(clock);
        var proof = new SupplyProof(wires, wires, Limits, clock);

        // One edge, and the power comes. From here on the switch is watched to open.
        proof.TryMakeEdge(clock.GetTimestamp());
        clock.Advance(Limits.LoopPeriod);
        Look(true);
        Assert.That(proof.HoldsEdgesBack, Is.True, "it waits for the switch to open");

        // This look begins inside the switch's own time to open, and comes back after it.
        clock.Advance(Limits.SupplyOpenTime - 3 * Limits.LoopPeriod);
        wires.Pause = TimeSpan.FromSeconds(0.3);
        Look(true);
        Assert.That(proof.Check.Fault, Is.Null, "by the look the pause came after");

        wires.Pause = TimeSpan.Zero;
        Look(isStuck);
        Look(isStuck);
        Assert.That(proof.Check.Fault, Is.EqualTo(isStuck ? HeadFinding.StartPowerStayedOn : (HeadFinding?)null));
        return;

        void Look(bool isOn)
        {
            wires.IsOn = isOn;
            proof.TryLook(clock.GetTimestamp());
        }
    }

    /// <summary>Both wires of a switch that says what the test sets, and then lets this much time go by.</summary>
    private sealed class Wires(FakeTimeProvider clock) : IHeartbeatLine, ISupplySense
    {
        /// <summary>What the next look sees.</summary>
        public bool IsOn { get; set; }

        /// <summary>How long a look takes to come back once it has seen the power.</summary>
        public TimeSpan Pause { get; set; }

        /// <summary>The edge always comes.</summary>
        public void MakeEdge()
        {
        }

        /// <summary>Sees the power first, and only then lets the time go by.</summary>
        public bool IsPowerOn()
        {
            bool isOn = IsOn;
            clock.Advance(Pause);
            return isOn;
        }
    }
}
