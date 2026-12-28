using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Contract.Qualification;

/// <summary>
/// A driver whose part stays down after a failure, or after it got too hot, until a trial shows it works again. The
/// driver knows when the next trial may come, and takes one only when it is asked to.
/// </summary>
/// <remarks>
/// Circuit Breaker, its half-open try: a part that failed is never let back in because time went by, only because one
/// bounded try came back. Whoever asks for the trial picks a moment when it disturbs nobody.
/// </remarks>
public interface IProvesAgain
{
    /// <summary>
    /// Whether a trial may be taken now, answered at once with nothing started. Ask it regularly, whatever the device's
    /// state: a part still held counts as in use only when this is asked, and its rest then starts again.
    /// </summary>
    bool IsTrialDue { get; }

    /// <summary>
    /// Takes one trial and answers whether it came back, which lets the part work again; one that fails throws as the
    /// part's fault. False means that none was taken, since none was due or something else stood in its way.
    /// </summary>
    Task<bool> TakeTrialAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Tells the driver that a call for these parts missed its deadline, which it can't tell from a caller who gave up.
    /// It answers at once, starts nothing and never throws.
    /// </summary>
    void KeepTimeout(IReadOnlyList<DevicePart> parts);
}
