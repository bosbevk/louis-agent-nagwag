namespace Nagwag.Devices.Service.Health;

/// <summary>Whether everything the device's profile needs is working, by what its parts have answered so far.</summary>
public enum Readiness
{
    /// <summary>Nothing needed has failed, but something needed hasn't answered yet.</summary>
    Waiting,

    /// <summary>Every required part answered ok, and every required capability has a part that did.</summary>
    Ready,

    /// <summary>A required part answered that it isn't ok, or every part of a required capability did.</summary>
    Lost
}
