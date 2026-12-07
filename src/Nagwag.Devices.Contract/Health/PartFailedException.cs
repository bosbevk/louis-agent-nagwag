namespace Nagwag.Devices.Contract.Health;

/// <summary>
/// A driver's sign that one of its parts has a hardware fault, and why. A driver throws it for nothing else, so the
/// device service can mark that part down at once and never mistake a cancellation or a refused argument for a fault.
/// </summary>
public sealed class PartFailedException : Exception
{
    /// <summary>The part named as failed, with why. A fault with no reason is refused.</summary>
    public PartFailedException(DevicePart part, string reason)
    {
        // The reason becomes the part's health, which never holds a fault without one.
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException(null, nameof(reason));

        Part = part;
        Reason = reason;
    }

    /// <summary>The part that failed.</summary>
    public DevicePart Part { get; }

    /// <summary>Why the driver says it failed.</summary>
    public string Reason { get; }
}
