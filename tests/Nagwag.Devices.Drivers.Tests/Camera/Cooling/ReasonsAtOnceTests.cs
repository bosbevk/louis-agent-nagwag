using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Allowing;
using Nagwag.Devices.Drivers.Tests.Clocks;

namespace Nagwag.Devices.Drivers.Tests.Camera.Cooling;

/// <summary>
/// Two things hold the camera back at once. Its health names the one a person must act on first, then the one that
/// holds the photos up the longest, and that it is only slowed comes last.
/// </summary>
public sealed class ReasonsAtOnceTests
{
    /// <summary>What can hold a camera back, from what is said first to what is said last.</summary>
    public enum Trouble
    {
        /// <summary>It can't be closed.</summary>
        WontClose,

        /// <summary>Somebody else's program has it.</summary>
        InUse,

        /// <summary>Its driver was stopped.</summary>
        DriverStopped,

        /// <summary>It is too hot.</summary>
        HeatStop,

        /// <summary>A still failed.</summary>
        Failure,

        /// <summary>Its start hasn't proved it.</summary>
        NotProved,

        /// <summary>It is too warm.</summary>
        Slowed
    }

    /// <summary>Two at once, and what the health then says.</summary>
    [TestCase(Trouble.WontClose, Trouble.InUse, PartReason.CannotClose)]
    [TestCase(Trouble.WontClose, Trouble.HeatStop, PartReason.CannotClose)]
    [TestCase(Trouble.InUse, Trouble.DriverStopped, PartReason.InUse)]
    [TestCase(Trouble.InUse, Trouble.HeatStop, PartReason.InUse)]
    [TestCase(Trouble.DriverStopped, Trouble.HeatStop, PartReason.ProtectionLockout)]
    [TestCase(Trouble.HeatStop, Trouble.Failure, PartReason.Overheated)]
    [TestCase(Trouble.InUse, Trouble.Slowed, PartReason.InUse)]
    [TestCase(Trouble.Failure, Trouble.Slowed, PartReason.BadReadings)]
    [TestCase(Trouble.NotProved, Trouble.Slowed, PartReason.NoResponse)]
    public void TheFirstOfThem_IsSaid(Trouble first, Trouble second, PartReason said)
    {
        var health = HealthWith([first, second]);

        Assert.That(health, Is.EqualTo(new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, said)));
    }

    /// <summary>What a camera's driver says of it with all of these at once.</summary>
    private static PartHealth HealthWith(IReadOnlyList<Trouble> troubles)
    {
        var state = new CameraModuleState(new SteppedClock());
        if (!troubles.Contains(Trouble.NotProved)) state.MarkQualified();
        if (troubles.Contains(Trouble.Failure)) state.KeepFailure(new CaptureFailedException(CameraCause.JpegInvalid));
        if (troubles.Contains(Trouble.InUse)) state.KeepLook(new CaptureFailedException(CameraCause.HeldElsewhere));
        if (troubles.Contains(Trouble.DriverStopped)) state.TakeTheStop();

        return state.Health(CameraStanding.Clear with
        {
            WontClose = troubles.Contains(Trouble.WontClose),
            Allowed = HeatAllowance.ForStage(StageWith(troubles))
        });
    }

    /// <summary>How warm the camera is with these.</summary>
    private static HeatStage StageWith(IReadOnlyList<Trouble> troubles)
    {
        if (troubles.Contains(Trouble.HeatStop)) return HeatStage.Stopped;
        return troubles.Contains(Trouble.Slowed) ? HeatStage.Warm : HeatStage.Normal;
    }
}
