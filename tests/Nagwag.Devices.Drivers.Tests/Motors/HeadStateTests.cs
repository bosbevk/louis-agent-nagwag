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

    /// <summary>A driver that has only just been made, over motors that are both cool.</summary>
    [SetUp]
    public void SetUp()
    {
        _clock = new FakeTimeProvider();
        _state = new HeadState(HeadLimits.Provisional, _clock);
        Cool(_state);
    }

    /// <summary>
    /// What only a new start ends is said first: a stopped driver, a lockout, a failed call or a failed supply. Then
    /// comes what can end by itself: a lost position, a motor that is too warm and a probe that can't be read. Each is
    /// tried alone, and each pair gives the first of the two, whichever of them came last.
    /// </summary>
    [Test]
    public void TheFaultsOrder_WhatOnlyANewStartEndsFirst()
    {
        (Action<HeadState> Happening, PartReason Reason)[] order =
        [
            (Stopped, PartReason.ProtectionLockout),
            (LockedOut, PartReason.ProtectionLockout),
            (FailedCall, PartReason.HardwareFault),
            (FailedSupply, PartReason.HardwareFault),
            (Lost, PartReason.PositionLost),
            (PanTooWarm, PartReason.Overheated),
            (TiltUnread, PartReason.BadReadings)
        ];

        Assert.Multiple(() =>
        {
            Assert.That(ReasonOf(), Is.Null, "none");
            for (int first = 0; first < order.Length; first++)
            {
                var (happening, reason) = order[first];
                Assert.That(ReasonOf(happening), Is.EqualTo(reason), $"{happening.Method.Name} alone");
                foreach (var (later, _) in order[(first + 1)..])
                {
                    Assert.That(ReasonOf(later, happening), Is.EqualTo(reason),
                        $"{later.Method.Name}, then {happening.Method.Name}");
                    Assert.That(ReasonOf(happening, later), Is.EqualTo(reason),
                        $"{happening.Method.Name}, then {later.Method.Name}");
                }
            }
        });
    }

    /// <summary>
    /// A head that is lost says so to whoever asks for just that, whatever worse thing its health names. Only a stopped
    /// one doesn't, since nothing waits for its position any more.
    /// </summary>
    [Test]
    public void ALostPosition_IsKnown_UnderAnyWorseFault()
    {
        Action<HeadState>[] worse = [LockedOut, FailedCall, FailedSupply];

        Assert.Multiple(() =>
        {
            Assert.That(After(Lost).IsPositionLost, Is.True, "alone");
            Assert.That(After(Lost, Settled).IsPositionLost, Is.False, "found again");
            Assert.That(After(Lost, Stopped).IsPositionLost, Is.False, "stopped");
            foreach (var happening in worse)
            {
                Assert.That(After(happening).IsPositionLost, Is.False, $"{happening.Method.Name} alone");
                Assert.That(After(Lost, happening).IsPositionLost, Is.True, $"with {happening.Method.Name}");
            }
        });
    }

    /// <summary>
    /// Finding the position again, and motors that are cool again, each end their own fault and leave every other one
    /// held.
    /// </summary>
    [Test]
    public void AFaultThatEnds_LeavesTheOthersHeld() =>
        Assert.Multiple(() =>
        {
            Assert.That(ReasonOf(Lost, Settled), Is.Null, "lost, then found");
            Assert.That(ReasonOf(LockedOut, Lost, Settled), Is.EqualTo(PartReason.ProtectionLockout),
                "found, but locked out");
            Assert.That(ReasonOf(FailedCall, Lost, Settled), Is.EqualTo(PartReason.HardwareFault),
                "found, with a failed call");
            Assert.That(ReasonOf(Stopped, Settled), Is.EqualTo(PartReason.ProtectionLockout), "found, but stopped");
            Assert.That(ReasonOf(PanTooWarm, Lost, Settled), Is.EqualTo(PartReason.Overheated), "found, but too warm");

            Assert.That(ReasonOf(PanTooWarm, Cool), Is.Null, "too warm, then cool");
            Assert.That(ReasonOf(TiltUnread, Cool), Is.Null, "unread, then cool");
            Assert.That(ReasonOf(PanTooWarm, Lost, Cool), Is.EqualTo(PartReason.PositionLost), "cool, but lost");
            Assert.That(ReasonOf(PanTooWarm, LockedOut, Cool), Is.EqualTo(PartReason.ProtectionLockout),
                "cool, but locked out");
            Assert.That(ReasonOf(PanTooWarm, FailedCall, Cool), Is.EqualTo(PartReason.HardwareFault),
                "cool, with a failed call");
        });

    /// <summary>
    /// An edge that couldn't be made is a fault of the supply and of the head, and nothing that mends the head's own
    /// faults ends it. A motor's failed call says nothing of the supply.
    /// </summary>
    [Test]
    public void AFailedEdge_TakesTheHeadAndTheSupplyDown()
    {
        FailedCall(_state);
        Assert.That(Reasons(), Is.EqualTo(new PartReason?[] { PartReason.HardwareFault, null }), "a failed call");

        SetUp();
        _state.Settle(Resting);
        Assert.That(Reasons(), Is.EqualTo(new PartReason?[] { null, null }), "nothing wrong");

        _state.KeepFailedSupply();
        var both = new PartReason?[] { PartReason.HardwareFault, PartReason.HardwareFault };
        Assert.That(Reasons(), Is.EqualTo(both), "a failed edge");

        _state.LosePosition();
        _state.Settle(Resting);
        Cool(_state);
        Assert.That(Reasons(), Is.EqualTo(both), "lost, found and cool again");
        return;

        PartReason?[] Reasons() => [.. _state.CheckHealth().Select(part => part.Reason)];
    }

    /// <summary>
    /// A head that has settled doesn't turn before both its motors are known to be cool. A motor that is too warm is
    /// said before another's probe.
    /// </summary>
    [Test]
    public void AMotorsWarmth_StandsAgainstTheHead()
    {
        var state = new HeadState(HeadLimits.Provisional, _clock);
        state.Settle(Resting);
        Assert.That(state.CheckPosition().Reason, Is.EqualTo(PartReason.NoResponse), "before any temperature");

        state.KeepWarmth(null, PartReason.Overheated);
        Assert.That(state.CheckPosition().Reason, Is.EqualTo(PartReason.Overheated), "tilt too warm");

        state.KeepWarmth(PartReason.NoResponse, PartReason.Overheated);
        Assert.That(state.CheckPosition().Reason, Is.EqualTo(PartReason.Overheated), "and pan unread");

        state.KeepWarmth(PartReason.BadReadings, null);
        Assert.That(state.CheckPosition().Reason, Is.EqualTo(PartReason.BadReadings), "pan unread alone");

        state.KeepWarmth(null, null);
        Assert.That(state.CheckPosition().Reason, Is.Null, "both cool");
    }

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

        TiltUnread(_state);
        Assert.That(Reason(), Is.EqualTo(PartReason.BadReadings), "with a probe that can't be read");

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

    /// <summary>
    /// Each of the nine pairs says whether both pulses are off, whether both are known, and whether either motor has
    /// one.
    /// </summary>
    [Test]
    public void EveryPairOfPulses_AnswersForBothMotors()
    {
        (PulsePair Pair, bool AreBothOff, bool AreBothKnown, bool IsEitherDriving)[] answers =
        [
            (new PulsePair(PulseState.Unknown, PulseState.Unknown), false, false, false),
            (new PulsePair(PulseState.Unknown, PulseState.Off), false, false, false),
            (new PulsePair(PulseState.Unknown, PulseState.Driving), false, false, true),
            (new PulsePair(PulseState.Off, PulseState.Unknown), false, false, false),
            (new PulsePair(PulseState.Off, PulseState.Off), true, true, false),
            (new PulsePair(PulseState.Off, PulseState.Driving), false, true, true),
            (new PulsePair(PulseState.Driving, PulseState.Unknown), false, false, true),
            (new PulsePair(PulseState.Driving, PulseState.Off), false, true, true),
            (new PulsePair(PulseState.Driving, PulseState.Driving), false, true, true)
        ];

        Assert.Multiple(() =>
        {
            foreach (var (pair, areBothOff, areBothKnown, isEitherDriving) in answers)
            {
                Assert.That(pair.AreBothOff, Is.EqualTo(areBothOff), $"{pair}, both off");
                Assert.That(pair.AreBothKnown, Is.EqualTo(areBothKnown), $"{pair}, both known");
                Assert.That(pair.IsEitherDriving, Is.EqualTo(isEitherDriving), $"{pair}, either driving");
            }
        });
    }

    /// <summary>
    /// The reason a head that had settled, with both motors cool, gives once these have happened to it, in this order.
    /// </summary>
    private PartReason? ReasonOf(params Action<HeadState>[] happenings) => After(happenings).CheckPosition().Reason;

    /// <summary>A head that had settled, with both motors cool, once these have happened to it in turn.</summary>
    private HeadState After(params Action<HeadState>[] happenings)
    {
        var state = new HeadState(HeadLimits.Provisional, _clock);
        state.Settle(Resting);
        Cool(state);
        foreach (var happening in happenings)
            happening(state);

        return state;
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

    /// <summary>The motors' supply failed.</summary>
    private static void FailedSupply(HeadState state) => state.KeepFailedSupply();

    /// <summary>The pan's motor was too warm, whatever is known of the tilt's.</summary>
    private static void PanTooWarm(HeadState state) =>
        state.KeepWarmth(PartReason.Overheated, state.Warmth.ReasonOf(AimAxis.Tilt));

    /// <summary>The tilt's probe gave no temperature that can be true, whatever is known of the pan's motor.</summary>
    private static void TiltUnread(HeadState state) =>
        state.KeepWarmth(state.Warmth.ReasonOf(AimAxis.Pan), PartReason.BadReadings);

    /// <summary>Both motors were cool.</summary>
    private static void Cool(HeadState state) => state.KeepWarmth(null, null);

    /// <summary>The head stood steady again.</summary>
    private static void Settled(HeadState state) => state.Settle(Resting);
}
