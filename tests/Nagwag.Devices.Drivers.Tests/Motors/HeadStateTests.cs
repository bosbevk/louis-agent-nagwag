using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors;
using Nagwag.Devices.Drivers.Motors.Hardware;

namespace Nagwag.Devices.Drivers.Tests.Motors;

/// <summary>What the head's driver holds gives one health, the first reason against turning it.</summary>
public sealed class HeadStateTests
{
    private static readonly AimAngles Resting = new(7, -4);

    private FakeTimeProvider _clock = null!;
    private HeadState _state = null!;

    /// <summary>A driver that has only just been made.</summary>
    [SetUp]
    public void SetUp()
    {
        _clock = new FakeTimeProvider();
        _state = new HeadState(HeadLimits.Provisional, _clock);
    }

    /// <summary>
    /// A stopped driver says so first, then a lost position, then a lockout, then a failed call: each alone, and each
    /// pair the first of the two. Finding the position again leaves the other faults held.
    /// </summary>
    [Test]
    public void TheFaultsOrder_PositionLostFirst() =>
        Assert.Multiple(() =>
        {
            Assert.That(ReasonOf(), Is.Null, "none");
            Assert.That(ReasonOf(Stopped), Is.EqualTo(PartReason.ProtectionLockout), "stopped");
            Assert.That(ReasonOf(Lost), Is.EqualTo(PartReason.PositionLost), "lost");
            Assert.That(ReasonOf(LockedOut), Is.EqualTo(PartReason.ProtectionLockout), "locked out");
            Assert.That(ReasonOf(FailedCall), Is.EqualTo(PartReason.HardwareFault), "a failed call");

            Assert.That(ReasonOf(Lost, Stopped), Is.EqualTo(PartReason.ProtectionLockout), "stopped and lost");
            Assert.That(ReasonOf(FailedCall, Stopped), Is.EqualTo(PartReason.ProtectionLockout),
                "stopped with a failed call");
            Assert.That(ReasonOf(LockedOut, Lost), Is.EqualTo(PartReason.PositionLost), "lost and locked out");
            Assert.That(ReasonOf(FailedCall, Lost), Is.EqualTo(PartReason.PositionLost), "lost with a failed call");
            Assert.That(ReasonOf(FailedCall, LockedOut), Is.EqualTo(PartReason.ProtectionLockout),
                "locked out with a failed call");

            Assert.That(ReasonOf(Lost, Settled), Is.Null, "lost, then found");
            Assert.That(ReasonOf(LockedOut, Lost, Settled), Is.EqualTo(PartReason.ProtectionLockout),
                "found, but locked out");
            Assert.That(ReasonOf(FailedCall, Lost, Settled), Is.EqualTo(PartReason.HardwareFault),
                "found, with a failed call");
            Assert.That(ReasonOf(Stopped, Settled), Is.EqualTo(PartReason.ProtectionLockout), "found, but stopped");
        });

    /// <summary>
    /// A loop that hasn't finished a pass for longer than the switch takes to open has lost the head: the motors have
    /// no power. A pass alone doesn't find it again, only a steady run after one.
    /// </summary>
    [Test]
    public void AStateWithNoPassForTheOpenTime_IsALostPosition()
    {
        _state.Settle(Resting);
        _state.FinishReads();

        _clock.Advance(TimeSpan.FromSeconds(1));
        Assert.That(Reason(), Is.Null, "at the open time");

        _clock.Advance(TimeSpan.FromTicks(1));
        Assert.That(Reason(), Is.EqualTo(PartReason.PositionLost), "one tick later");

        _state.FinishReads();
        Assert.That(Reason(), Is.EqualTo(PartReason.PositionLost), "after one more pass");

        _state.Settle(Resting);
        Assert.That(Reason(), Is.Null, "after a steady run");
    }

    /// <summary>Passes that keep coming keep the head known, for as long as they come.</summary>
    [Test]
    public void PassesThatKeepComing_KeepThePosition()
    {
        _state.Settle(Resting);
        for (int pass = 0; pass < 60; pass++)
        {
            _state.FinishReads();
            _clock.Advance(TimeSpan.FromMilliseconds(50));
        }

        Assert.That(Reason(), Is.Null);
    }

    /// <summary>
    /// A head that has never settled doesn't answer yet, however long it waits for its first pass, and a fault found
    /// meanwhile is said instead.
    /// </summary>
    [Test]
    public void AHeadThatHasNeverSettled_IsNotReady()
    {
        _clock.Advance(TimeSpan.FromMinutes(1));
        Assert.That(Reason(), Is.EqualTo(PartReason.NoResponse), "before its first pass");
        Assert.That(_state.CheckPosition().Condition, Is.EqualTo(PartCondition.Unavailable));

        _state.KeepFailedCall(AimAxis.Pan);
        Assert.That(Reason(), Is.EqualTo(PartReason.HardwareFault), "with a failed call");
    }

    /// <summary>The aim is where the head last settled. Losing the position doesn't change it.</summary>
    [Test]
    public void Aim_IsWhereTheHeadLastSettled()
    {
        Assert.That(_state.Aim, Is.EqualTo(AimAngles.Home), "before it first settles");

        _state.Settle(Resting);
        Assert.That(_state.Aim, Is.EqualTo(Resting), "settled");

        _state.LosePosition();
        Assert.That(_state.Aim, Is.EqualTo(Resting), "lost");
    }

    /// <summary>
    /// Each motor's pulse is unknown until a call to it returns, and unknown again after one that throws. That fault
    /// stays held even once a stop has worked.
    /// </summary>
    [Test]
    public void EachPulse_IsWhatItsLastCallLeft()
    {
        _state.Settle(Resting);
        Assert.That(Pulses(), Is.EqualTo((PulseState.Unknown, PulseState.Unknown)), "before any call");

        _state.KeepOff(AimAxis.Pan);
        _state.KeepDriving(AimAxis.Tilt);
        Assert.That(Pulses(), Is.EqualTo((PulseState.Off, PulseState.Driving)), "calls that returned");
        Assert.That(Reason(), Is.Null);

        _state.KeepFailedCall(AimAxis.Tilt);
        Assert.That(Pulses(), Is.EqualTo((PulseState.Off, PulseState.Unknown)), "a call that threw");

        _state.KeepOff(AimAxis.Tilt);
        Assert.That(Pulses(), Is.EqualTo((PulseState.Off, PulseState.Off)), "then a stop that worked");
        Assert.That(Reason(), Is.EqualTo(PartReason.HardwareFault));
    }

    /// <summary>The reason a head that had settled gives once these have happened to it, in this order.</summary>
    private PartReason? ReasonOf(params Action<HeadState>[] happenings)
    {
        var state = new HeadState(HeadLimits.Provisional, _clock);
        state.Settle(Resting);
        foreach (var happening in happenings)
            happening(state);

        return state.CheckPosition().Reason;
    }

    /// <summary>The reason the head gives now, or none when it may turn.</summary>
    private PartReason? Reason() => _state.CheckPosition().Reason;

    /// <summary>What both motors' pulses do now.</summary>
    private (PulseState Pan, PulseState Tilt) Pulses() =>
        (_state.PulseOf(AimAxis.Pan), _state.PulseOf(AimAxis.Tilt));

    /// <summary>The driver was stopped.</summary>
    private static void Stopped(HeadState state) => state.MarkStopped();

    /// <summary>The position was lost.</summary>
    private static void Lost(HeadState state) => state.LosePosition();

    /// <summary>The motors stalled too often.</summary>
    private static void LockedOut(HeadState state) => state.LockOut();

    /// <summary>A call to a motor threw.</summary>
    private static void FailedCall(HeadState state) => state.KeepFailedCall(AimAxis.Pan);

    /// <summary>The head stood steady again.</summary>
    private static void Settled(HeadState state) => state.Settle(Resting);
}
