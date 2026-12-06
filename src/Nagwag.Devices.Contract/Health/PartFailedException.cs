namespace Nagwag.Devices.Contract.Health;

/// <summary>
/// A driver's sign that one of its parts has a hardware fault. A driver throws it for nothing else, so the device
/// service can mark that part down at once and never mistake a cancellation or a refused argument for a fault.
/// </summary>
public sealed class PartFailedException : Exception
{
    /// <summary>The part named as failed.</summary>
    public PartFailedException(DevicePart part) => Part = part;

    /// <summary>The part that failed.</summary>
    public DevicePart Part { get; }
}
