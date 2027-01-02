using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reasons;
using Nagwag.Devices.Drivers.Camera.Hardware;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware;

/// <summary>
/// Each cause of a failed capture gives the camera module the health it means: a fault for anything that broke, bad
/// readings for a still that isn't one or has no right time, no response for a child that ran out of time, a camera in
/// use for one somebody else holds, and one that can't be closed for a child that won't end.
/// </summary>
public sealed class CaptureFailedExceptionTests
{
    /// <summary>Each cause gives its own reason.</summary>
    [TestCase(CameraCause.StartFailed, PartReason.HardwareFault)]
    [TestCase(CameraCause.ExitFailed, PartReason.HardwareFault)]
    [TestCase(CameraCause.NoCameraMemory, PartReason.HardwareFault)]
    [TestCase(CameraCause.HeldElsewhere, PartReason.InUse)]
    [TestCase(CameraCause.JpegInvalid, PartReason.BadReadings)]
    [TestCase(CameraCause.JpegOversized, PartReason.BadReadings)]
    [TestCase(CameraCause.TimeInvalid, PartReason.BadReadings)]
    [TestCase(CameraCause.TimedOut, PartReason.NoResponse)]
    [TestCase(CameraCause.ReadFailed, PartReason.HardwareFault)]
    [TestCase(CameraCause.Unreapable, PartReason.CannotClose)]
    public void EachCause_GivesItsReason(CameraCause cause, PartReason reason) =>
        Assert.That(new CaptureFailedException(cause).Reason, Is.EqualTo(reason));

    /// <summary>Every cause's reason is a driver's to give, so the module can always be marked down with it.</summary>
    [Test]
    public void EveryCause_GivesAReasonADriverMayGive() =>
        Assert.That(Enum.GetValues<CameraCause>().Select(cause => new CaptureFailedException(cause).Reason),
            Has.All.Matches<PartReason>(PartReasonOwnership.IsDrivers));
}
