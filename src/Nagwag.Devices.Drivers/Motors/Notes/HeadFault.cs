using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Drivers.Motors.Notes;

/// <summary>
/// One thing that is wrong with the head, and the axis of the motor whose fault alone it is. It names none when both
/// motors share it, or when it is of the head itself or of its supply.
/// </summary>
internal sealed record HeadFault(PartReason Reason, AimAxis? Axis = null);
