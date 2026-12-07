using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Service.Tests.Health.Fakes;

/// <summary>
/// A driver that answers its parts ok, until a test makes its health check throw, and again once the test lets it
/// answer. It counts every check it was asked for.
/// </summary>
internal sealed class FailingHealthDriver(params DevicePart[] parts) : IReportsHealth
{
    private Exception? _failure;
    private int _asked;

    /// <summary>How many checks the driver has been asked for so far.</summary>
    public int Asked => Volatile.Read(ref _asked);

    /// <summary>Every check from now on throws this, as a driver that can't reach its hardware would.</summary>
    public void FailWith(Exception failure) => Volatile.Write(ref _failure, failure);

    /// <summary>Every check from now on answers its parts ok again.</summary>
    public void Answer() => Volatile.Write(ref _failure, null);

    /// <summary>
    /// Counts the ask, then ends as its caller's cancellation when the caller gave up, throws what the test set, or
    /// answers every part ok.
    /// </summary>
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _asked);
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled<IReadOnlyList<PartHealth>>(cancellationToken);

        var failure = Volatile.Read(ref _failure);
        if (failure is not null)
            return Task.FromException<IReadOnlyList<PartHealth>>(failure);

        IReadOnlyList<PartHealth> health = [.. parts.Select(PartHealth.Ok)];
        return Task.FromResult(health);
    }
}
