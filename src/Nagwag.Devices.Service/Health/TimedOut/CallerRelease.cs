namespace Nagwag.Devices.Service.Health.TimedOut;

/// <summary>
/// When a caller who cancels is let go of a call with a deadline: at once, or only once the driver's call has ended.
/// Either way the cancellation reaches the driver, and the deadline lets the caller go at the latest.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum CallerRelease
{
    /// <summary>The caller is let go as soon as it cancels, while the call goes on behind it.</summary>
    OnCancellation,

    /// <summary>
    /// The caller waits for the call to end, its deadline at most, so whatever it holds for the call is held until the
    /// driver is done with it.
    /// </summary>
    WhenTheCallEnds
}
