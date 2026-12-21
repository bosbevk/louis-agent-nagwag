using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Service.Tests.Health.TimedOut;

/// <summary>
/// A driver whose health check answers every one of its parts ok, unless the test holds it, when it hangs deaf to its
/// token until let go.
/// </summary>
internal sealed class HangingDriver(params DevicePart[] parts) : IReportsHealth
{
    /// <summary>The gate each check stops at, and how many checks reached it.</summary>
    public DriverHold Checks { get; } = new();

    /// <summary>The parts this driver answers for.</summary>
    public IReadOnlyList<DevicePart> Parts { get; } = parts;

    /// <summary>Answers each part ok, once the gate lets the check through.</summary>
    public async Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken)
    {
        await Checks.PassAsync();
        return [.. Parts.Select(PartHealth.Ok)];
    }
}
