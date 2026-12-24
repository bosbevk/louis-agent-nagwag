using Nagwag.Devices.Contract.Health.Reasons;

namespace Nagwag.Devices.Contract.Health;

/// <summary>
/// A driver's sign that one of its parts has a hardware fault: the part, why as a code, and the driver's own words,
/// which only the device's own log reads. Its message never holds them.
/// </summary>
public sealed class PartFailedException : Exception
{
    /// <summary>
    /// The part named as failed, why, and what the driver said and what else is wrong, if anything. A part that isn't
    /// one is refused, and so is a reason that isn't a driver's to give or a second that can't stand beside the first.
    /// </summary>
    public PartFailedException(DevicePart part, PartReason reason, string? detail = null, PartReason? beside = null)
    {
        // The part is named in the device's log and its health, so it must be one that has a name.
        if (!Enum.IsDefined(part))
            throw new ArgumentException(null, nameof(part));

        // The reason becomes the part's health, and a driver speaks only of its hardware, never the device's setup.
        if (!PartReasonOwnership.IsDrivers(reason))
            throw new ArgumentException(null, nameof(reason));
        if (beside is { } second && !PartReasonOwnership.MayStandBeside(second, reason))
            throw new ArgumentException(null, nameof(beside));

        Part = part;
        Reason = reason;
        Beside = beside;
        Detail = detail;
    }

    /// <summary>The part that failed.</summary>
    public DevicePart Part { get; }

    /// <summary>Why the driver says it failed.</summary>
    public PartReason Reason { get; }

    /// <summary>What else is wrong that the first reason would hide, such as a lost position; none otherwise.</summary>
    public PartReason? Beside { get; }

    /// <summary>The driver's own words, for the device's own log alone.</summary>
    public string? Detail { get; }
}
