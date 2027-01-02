using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Qualification;

namespace Nagwag.Devices.Service.Hosting.Qualification;

/// <summary>A driver that proves itself at the start, and the parts it answers for.</summary>
internal sealed record QualifyingDriver(IQualifies Driver, IReadOnlyList<DevicePart> Parts)
{
    /// <summary>
    /// How long this driver alone may take, or none for one that has the time the settings give every driver.
    /// </summary>
    public TimeSpan? OwnDeadline { get; init; }
}
