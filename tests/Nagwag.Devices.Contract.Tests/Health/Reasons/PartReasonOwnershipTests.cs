using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reasons;

namespace Nagwag.Devices.Contract.Tests.Health.Reasons;

/// <summary>
/// Every reason has its owner written in: the five the register says from the device's setup and its own checks, and
/// the others, which a driver says of its hardware; a number that is no reason has none.
/// </summary>
public class PartReasonOwnershipTests
{
    /// <summary>Each reason has the owner the contract gives it, and a driver may give only its own.</summary>
    [TestCase(PartReason.NotCheckedYet, PartReasonOwner.Register)]
    [TestCase(PartReason.NotFitted, PartReasonOwner.Register)]
    [TestCase(PartReason.NotMonitored, PartReasonOwner.Register)]
    [TestCase(PartReason.NoDriver, PartReasonOwner.Register)]
    [TestCase(PartReason.NoResponse, PartReasonOwner.Driver)]
    [TestCase(PartReason.BadReadings, PartReasonOwner.Driver)]
    [TestCase(PartReason.PositionLost, PartReasonOwner.Driver)]
    [TestCase(PartReason.Overheated, PartReasonOwner.Driver)]
    [TestCase(PartReason.HeatUnread, PartReasonOwner.Driver)]
    [TestCase(PartReason.CannotClose, PartReasonOwner.Driver)]
    [TestCase(PartReason.CameraOffUnseen, PartReasonOwner.Driver)]
    [TestCase(PartReason.InUse, PartReasonOwner.Driver)]
    [TestCase(PartReason.HardwareFault, PartReasonOwner.Driver)]
    [TestCase(PartReason.OverCurrent, PartReasonOwner.Driver)]
    [TestCase(PartReason.ProtectionLockout, PartReasonOwner.Driver)]
    [TestCase(PartReason.DriverTimedOut, PartReasonOwner.Register)]
    public void EachReason_HasItsOwner(PartReason reason, PartReasonOwner owner) =>
        Assert.Multiple(() =>
        {
            Assert.That(PartReasonOwnership.Of(reason), Is.EqualTo(owner));
            Assert.That(PartReasonOwnership.IsDrivers(reason), Is.EqualTo(owner == PartReasonOwner.Driver));
        });

    /// <summary>
    /// Every reason there is has an owner, so a reason added to the enum fails here until the contract names its owner.
    /// </summary>
    [Test]
    public void EveryReason_HasAnOwner() =>
        Assert.That(() => Enum.GetValues<PartReason>().Select(PartReasonOwnership.Of).ToList(), Throws.Nothing);

    /// <summary>A number that is no reason has no owner, and is no driver's.</summary>
    [Test]
    public void ANumberThatIsntAReason_HasNoOwner() =>
        Assert.Multiple(() =>
        {
            Assert.That(() => PartReasonOwnership.Of((PartReason)99),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("reason"));
            Assert.That(PartReasonOwnership.IsDrivers((PartReason)99), Is.False);
        });
}
