using System.Reflection;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Contract.Tests.Health;

/// <summary>
/// A part's health always says why it isn't ok, every part and condition travels by a name of its own, and a driver's
/// sign of a fault names the part that failed.
/// </summary>
public class PartHealthTests
{
    /// <summary>A part that works needs no reason.</summary>
    [Test]
    public void AnOkPart_NeedsNoReason()
    {
        var health = PartHealth.Ok(DevicePart.Speaker);

        Assert.Multiple(() =>
        {
            Assert.That(health.Condition, Is.EqualTo(PartCondition.Ok));
            Assert.That(health.Reason, Is.Null);
        });
    }

    /// <summary>A part that works with a reason is refused, naming the reason as what's wrong.</summary>
    [Test]
    public void AnOkPart_WithAReason_IsRefused()
    {
        var refusal = Assert.Throws<ArgumentException>(() =>
            _ = new PartHealth(DevicePart.Radar, PartCondition.Ok, PartReason.NoResponse));

        Assert.That(refusal.ParamName, Is.EqualTo("reason"));
    }

    /// <summary>
    /// The reasons are the device's own codes, each with the name it travels by, so another one must be named here
    /// too.
    /// </summary>
    [Test]
    public void TheReasons_AreTheseCodes_EachByItsName() =>
        Assert.That(Enum.GetValues<PartReason>().Select(reason => reason.Wire()),
            Is.EqualTo(new[]
            {
                "not_checked_yet", "not_fitted", "not_monitored", "no_driver", "no_response", "bad_readings",
                "position_lost", "overheated", "heat_unread", "cannot_close", "camera_off_unseen", "in_use",
                "hardware_fault", "over_current", "protection_lockout", "driver_timed_out"
            }));

    /// <summary>
    /// The parts are the camera's whole hardware, as the complete camera's plan lists it, each part named whether or
    /// not a driver answers for it yet.
    /// </summary>
    [Test]
    public void TheParts_AreTheCamerasWholeHardware() =>
        Assert.That(Enum.GetValues<DevicePart>(),
            Is.EquivalentTo((DevicePart[])
            [
                DevicePart.CameraModule, DevicePart.FrameStore, DevicePart.HeadPosition, DevicePart.ServoSupply,
                DevicePart.CoreSupply, DevicePart.Radar, DevicePart.HeatSensor, DevicePart.ThermalSensor,
                DevicePart.Sonar, DevicePart.InfraredLights, DevicePart.Microphones, DevicePart.Speaker,
                DevicePart.BoardLink
            ]));

    /// <summary>A part that isn't ok, with its reason, is kept as given.</summary>
    [TestCase(PartCondition.Degraded)]
    [TestCase(PartCondition.Unavailable)]
    [TestCase(PartCondition.NotFitted)]
    [TestCase(PartCondition.NotMonitored)]
    public void APartNotOk_WithItsReason_IsKept(PartCondition condition)
    {
        var health = new PartHealth(DevicePart.Radar, condition, PartReason.NoResponse);

        Assert.That(health.Reason, Is.EqualTo(PartReason.NoResponse));
    }

    /// <summary>A part that isn't ok with no reason is refused, naming the reason as what's wrong.</summary>
    [TestCase(PartCondition.Degraded)]
    [TestCase(PartCondition.Unavailable)]
    [TestCase(PartCondition.NotFitted)]
    [TestCase(PartCondition.NotMonitored)]
    public void APartNotOk_WithNoReason_IsRefused(PartCondition condition)
    {
        var refusal = Assert.Throws<ArgumentException>(() => _ = new PartHealth(DevicePart.Radar, condition, null));

        Assert.That(refusal.ParamName, Is.EqualTo("reason"));
    }

    /// <summary>A number that isn't one of the codes is no reason, and is refused the same way.</summary>
    [Test]
    public void APartNotOk_WithACodeThatIsntOne_IsRefused()
    {
        var refusal = Assert.Throws<ArgumentException>(() =>
            _ = new PartHealth(DevicePart.Radar, PartCondition.Unavailable, (PartReason)99));

        Assert.That(refusal.ParamName, Is.EqualTo("reason"));
    }

    /// <summary>A second reason is kept beside the first, and nothing stands there unless one is given.</summary>
    [Test]
    public void ASecondReason_IsKeptBesideTheFirst()
    {
        var lost = new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, PartReason.ProtectionLockout,
            PartReason.PositionLost);
        var steady = new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, PartReason.ProtectionLockout);

        Assert.Multiple(() =>
        {
            Assert.That((lost.Reason, lost.Beside),
                Is.EqualTo((PartReason.ProtectionLockout, PartReason.PositionLost)));
            Assert.That(steady.Beside, Is.Null);
        });
    }

    /// <summary>
    /// A second reason is refused beside none, when it only says the first again, when it is the register's own to
    /// give, and when it isn't one of the codes, naming the second reason as what's wrong.
    /// </summary>
    [TestCase(PartCondition.Ok, null, PartReason.PositionLost)]
    [TestCase(PartCondition.Unavailable, PartReason.PositionLost, PartReason.PositionLost)]
    [TestCase(PartCondition.Unavailable, PartReason.HardwareFault, PartReason.NotCheckedYet)]
    [TestCase(PartCondition.Unavailable, PartReason.HardwareFault, (PartReason)99)]
    public void ASecondReason_ThatCantStandThere_IsRefused(PartCondition condition, PartReason? reason,
        PartReason beside)
    {
        var refusal = Assert.Throws<ArgumentException>(() =>
            _ = new PartHealth(DevicePart.HeadPosition, condition, reason, beside));

        Assert.That(refusal.ParamName, Is.EqualTo("beside"));
    }

    /// <summary>
    /// A number that isn't one of the conditions, or isn't one of the parts, is refused the same way, naming which,
    /// so a health never holds what has no name to travel by.
    /// </summary>
    [Test]
    public void AConditionOrAPartThatIsntOne_IsRefused()
    {
        var condition = Assert.Throws<ArgumentException>(() =>
            _ = new PartHealth(DevicePart.Radar, (PartCondition)42, PartReason.NoResponse));
        var part = Assert.Throws<ArgumentException>(() =>
            _ = new PartHealth((DevicePart)42, PartCondition.Unavailable, PartReason.NoResponse));

        Assert.Multiple(() =>
        {
            Assert.That(condition.ParamName, Is.EqualTo("condition"));
            Assert.That(part.ParamName, Is.EqualTo("part"));
        });
    }

    /// <summary>Every part travels by a name of its own.</summary>
    [Test]
    public void EveryPart_HasAWireNameOfItsOwn() => AssertEachHasItsOwnWireName<DevicePart>();

    /// <summary>Every condition travels by a name of its own.</summary>
    [Test]
    public void EveryCondition_HasAWireNameOfItsOwn() => AssertEachHasItsOwnWireName<PartCondition>();

    /// <summary>A driver's sign of a fault names the part that failed, why, and what the driver said.</summary>
    [TestCase(DevicePart.CameraModule)]
    [TestCase(DevicePart.Speaker)]
    public void APartFailed_NamesThePartWhyAndTheDriversWords(DevicePart part)
    {
        var failed = new PartFailedException(part, PartReason.NoResponse, "no frame for two seconds");

        Assert.Multiple(() =>
        {
            Assert.That(failed.Part, Is.EqualTo(part));
            Assert.That(failed.Reason, Is.EqualTo(PartReason.NoResponse));
            Assert.That(failed.Detail, Is.EqualTo("no frame for two seconds"));
        });
    }

    /// <summary>The driver's own words never reach the fault's message, which whoever catches it may pass on.</summary>
    [Test]
    public void APartFailed_KeepsTheDriversWords_OutOfItsMessage()
    {
        var failed = new PartFailedException(DevicePart.Radar, PartReason.NoResponse, "lost /dev/ttyS2 on camera-07");

        Assert.That(failed.Message, Does.Not.Contain("ttyS2").And.Not.Contain("camera-07"));
    }

    /// <summary>A number that isn't one of the codes is refused, naming the reason, as a health's is.</summary>
    [Test]
    public void APartFailed_WithACodeThatIsntOne_IsRefused()
    {
        var refusal = Assert.Throws<ArgumentException>(() =>
            _ = new PartFailedException(DevicePart.Radar, (PartReason)99));

        Assert.That(refusal.ParamName, Is.EqualTo("reason"));
    }

    /// <summary>
    /// A driver's fault gives only a driver's reason: one of the register's own, which says the device's setup or its
    /// checks, is refused, naming the reason.
    /// </summary>
    [TestCase(PartReason.NotCheckedYet)]
    [TestCase(PartReason.NotFitted)]
    [TestCase(PartReason.NotMonitored)]
    [TestCase(PartReason.NoDriver)]
    public void APartFailed_WithTheRegistersReason_IsRefused(PartReason reason)
    {
        var refusal = Assert.Throws<ArgumentException>(() => _ = new PartFailedException(DevicePart.Radar, reason));

        Assert.That(refusal.ParamName, Is.EqualTo("reason"));
    }

    /// <summary>Each of a driver's own five reasons is kept as given.</summary>
    [TestCase(PartReason.NoResponse)]
    [TestCase(PartReason.BadReadings)]
    [TestCase(PartReason.PositionLost)]
    [TestCase(PartReason.Overheated)]
    [TestCase(PartReason.HardwareFault)]
    public void APartFailed_WithADriversReason_IsKept(PartReason reason) =>
        Assert.That(new PartFailedException(DevicePart.Radar, reason).Reason, Is.EqualTo(reason));

    /// <summary>A driver's second reason is kept beside its first, and there is none unless it gives one.</summary>
    [Test]
    public void APartFailed_WithASecondReason_KeepsBoth()
    {
        var both = new PartFailedException(DevicePart.HeadPosition, PartReason.ProtectionLockout,
            beside: PartReason.PositionLost);

        Assert.Multiple(() =>
        {
            Assert.That((both.Reason, both.Beside),
                Is.EqualTo((PartReason.ProtectionLockout, PartReason.PositionLost)));
            Assert.That(new PartFailedException(DevicePart.HeadPosition, PartReason.HardwareFault).Beside, Is.Null);
        });
    }

    /// <summary>
    /// A driver's second reason keeps a health's rule: one that only says the first again, the register's own or one
    /// that isn't a code is refused, naming the second reason.
    /// </summary>
    [TestCase(PartReason.HardwareFault)]
    [TestCase(PartReason.NotCheckedYet)]
    [TestCase((PartReason)99)]
    public void APartFailed_WithASecondReasonThatCantStandThere_IsRefused(PartReason beside)
    {
        var refusal = Assert.Throws<ArgumentException>(() =>
            _ = new PartFailedException(DevicePart.HeadPosition, PartReason.HardwareFault, beside: beside));

        Assert.That(refusal.ParamName, Is.EqualTo("beside"));
    }

    /// <summary>A number that isn't one of the parts is refused, naming the part, as a health's is.</summary>
    [Test]
    public void APartFailed_WithAPartThatIsntOne_IsRefused()
    {
        var refusal = Assert.Throws<ArgumentException>(() =>
            _ = new PartFailedException((DevicePart)42, PartReason.NoResponse));

        Assert.That(refusal.ParamName, Is.EqualTo("part"));
    }

    /// <summary>Each member of the enum is marked with a wire name, and no two share one.</summary>
    private static void AssertEachHasItsOwnWireName<TChoice>()
        where TChoice : struct, Enum
    {
        var names = Enum.GetValues<TChoice>().Select(WireNameOf).ToList();

        Assert.That(names, Has.None.Null);
        Assert.That(names, Is.Unique);
    }

    /// <summary>Reads the name a member is marked with, or nothing when it isn't marked.</summary>
    private static string? WireNameOf<TChoice>(TChoice choice)
        where TChoice : struct, Enum =>
        typeof(TChoice).GetField(choice.ToString())!.GetCustomAttribute<WireNameAttribute>()?.Name;
}
