using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Service.Hosting.Composition;

/// <summary>
/// How a device was put together: the parts it runs as pretend, each once and in the enum's order, so an agent reading
/// its health knows which answers came from no real hardware.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record FittedComposition
{
    /// <summary>
    /// A composition running these parts as pretend. A part that isn't one of the contract's is refused.
    /// </summary>
    public FittedComposition(IReadOnlyList<DevicePart> pretendParts)
    {
        // Only the contract's own parts travel in the device's health, so nothing else can be named pretend.
        if (!pretendParts.All(Enum.IsDefined))
            throw new ArgumentException(null, nameof(pretendParts));

        PretendParts = [.. pretendParts.Distinct().Order()];
    }

    /// <summary>The parts the device runs as pretend.</summary>
    public IReadOnlyList<DevicePart> PretendParts { get; }
}
