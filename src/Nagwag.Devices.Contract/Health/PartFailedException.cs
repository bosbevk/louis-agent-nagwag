namespace Nagwag.Devices.Contract.Health;

/// <summary>
/// A driver's sign that one of its parts has a hardware fault: the part, why as a code, and the driver's own words,
/// which only the device's own log reads. Its message never holds them.
/// </summary>
public sealed class PartFailedException : Exception
{
    /// <summary>The part named as failed, why, and what the driver said, if anything. A code that isn't one is
    /// refused.</summary>
    public PartFailedException(DevicePart part, PartReason reason, string? detail = null)
    {
        // The reason becomes the part's health, which holds only a code that is one.
        if (!Enum.IsDefined(reason))
            throw new ArgumentException(null, nameof(reason));

        Part = part;
        Reason = reason;
        Detail = detail;
    }

    /// <summary>The part that failed.</summary>
    public DevicePart Part { get; }

    /// <summary>Why the driver says it failed.</summary>
    public PartReason Reason { get; }

    /// <summary>The driver's own words, for the device's own log alone.</summary>
    public string? Detail { get; }
}
