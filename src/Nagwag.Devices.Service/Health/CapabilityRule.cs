using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Service.Health;

/// <summary>
/// Something the device needs that any one of several parts gives, such as presence from the radar or the heat
/// sensor. It holds while one of them works.
/// </summary>
public sealed record CapabilityRule(IReadOnlyList<DevicePart> AnyOf);
