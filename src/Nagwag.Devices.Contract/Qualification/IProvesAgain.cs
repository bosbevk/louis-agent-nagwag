namespace Nagwag.Devices.Contract.Qualification;

/// <summary>
/// A driver whose part stays down after a failure until a trial shows it works again. The driver knows when the next
/// trial may come, and takes one only when it is asked to.
/// </summary>
/// <remarks>
/// Circuit Breaker, its half-open try: a part that failed is never let back in because time went by, only because one
/// bounded try came back. Whoever asks for the trial picks a moment when it disturbs nobody.
/// </remarks>
public interface IProvesAgain
{
    /// <summary>Whether a trial may be taken now. It answers at once and starts nothing.</summary>
    bool IsTrialDue { get; }

    /// <summary>
    /// Takes one trial and hands nothing back: one that comes back lets the part work again, and one that fails throws
    /// as the part's fault. It does nothing when no trial is due.
    /// </summary>
    Task TakeTrialAsync(CancellationToken cancellationToken);
}
