using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Stopping;

namespace Nagwag.Devices.Service.Hosting.Stopping;

/// <summary>A driver the device's stop must end, and the parts it answers for.</summary>
internal sealed record StoppingDriver(IStops Driver, IReadOnlyList<DevicePart> Parts);
