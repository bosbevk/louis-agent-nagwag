namespace Nagwag.Devices.Contract.Health.Reasons;

/// <summary>
/// Which reasons are the health register's alone and which a driver may give, each of them named here, so a new
/// reason has no owner until it is written in.
/// </summary>
public static class PartReasonOwnership
{
    /// <summary>Who may give this reason.</summary>
    public static PartReasonOwner Of(PartReason reason) => reason switch
    {
        PartReason.NotCheckedYet => PartReasonOwner.Register,
        PartReason.NotFitted => PartReasonOwner.Register,
        PartReason.NotMonitored => PartReasonOwner.Register,
        PartReason.NoDriver => PartReasonOwner.Register,
        PartReason.NoResponse => PartReasonOwner.Driver,
        PartReason.BadReadings => PartReasonOwner.Driver,
        PartReason.PositionLost => PartReasonOwner.Driver,
        PartReason.Overheated => PartReasonOwner.Driver,
        PartReason.HeatUnread => PartReasonOwner.Driver,
        PartReason.CannotClose => PartReasonOwner.Driver,
        PartReason.CameraOffUnseen => PartReasonOwner.Driver,
        PartReason.InUse => PartReasonOwner.Driver,
        PartReason.HardwareFault => PartReasonOwner.Driver,
        PartReason.OverCurrent => PartReasonOwner.Driver,
        PartReason.ProtectionLockout => PartReasonOwner.Driver,
        PartReason.DriverTimedOut => PartReasonOwner.Register,
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, null)
    };

    /// <summary>
    /// Whether a driver may give this reason of its own hardware; a number that is no reason is no one's.
    /// </summary>
    public static bool IsDrivers(PartReason reason) => Enum.IsDefined(reason) && Of(reason) == PartReasonOwner.Driver;

    /// <summary>
    /// Whether this reason may be said beside a first one: there is a first, it says something else, and it is a
    /// driver's to give.
    /// </summary>
    public static bool MayStandBeside(PartReason beside, PartReason? first) =>
        first.HasValue && beside != first && IsDrivers(beside);
}
