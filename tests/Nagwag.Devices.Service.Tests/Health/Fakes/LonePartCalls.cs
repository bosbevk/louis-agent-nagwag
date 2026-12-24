using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.TimedOut;

namespace Nagwag.Devices.Service.Tests.Health.Fakes;

/// <summary>
/// The way to the drivers for a tool's own test, over a register nothing else reads: a fault still marks its part down
/// there, but the test asks only the tool.
/// </summary>
internal static class LonePartCalls
{
    /// <summary>A new way to the drivers, over a register of a camera with no parts fitted.</summary>
    public static PartCalls Create() =>
        new(new HealthRegister(DeviceProfile.Camera, [], NullLogger<HealthRegister>.Instance),
            new OverdueCalls(TimeProvider.System, NullLogger<OverdueCalls>.Instance), camera: null);
}
