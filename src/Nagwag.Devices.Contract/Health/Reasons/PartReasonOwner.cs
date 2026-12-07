namespace Nagwag.Devices.Contract.Health.Reasons;

/// <summary>Who may give a part's reason: the device's own health register alone, or a driver.</summary>
public enum PartReasonOwner
{
    /// <summary>Only the device's health register says it, from its setup and its own checks.</summary>
    Register,

    /// <summary>A driver says it of its own hardware.</summary>
    Driver
}
