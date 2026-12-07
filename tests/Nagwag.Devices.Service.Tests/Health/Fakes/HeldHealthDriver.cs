using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Service.Tests.Health.Fakes;

/// <summary>
/// A driver whose every health check waits until the test answers or fails it, so a test can let a check end late,
/// after a mark-down or after a later check, in whatever order it likes.
/// </summary>
internal sealed class HeldHealthDriver : IReportsHealth
{
    private readonly Lock _gate = new();
    private readonly List<TaskCompletionSource<IReadOnlyList<PartHealth>>> _checks = [];

    /// <summary>How many checks the driver has been asked for so far.</summary>
    public int Asked
    {
        get
        {
            lock (_gate)
                return _checks.Count;
        }
    }

    /// <summary>A check that waits for the test's answer, or ends when its caller gives up.</summary>
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken)
    {
        var check = new TaskCompletionSource<IReadOnlyList<PartHealth>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_gate)
            _checks.Add(check);

        return check.Task.WaitAsync(cancellationToken);
    }

    /// <summary>Answers one check, by the order it was asked in, the first being 0, with these parts' health.</summary>
    public void Answer(int check, params PartHealth[] health)
    {
        TaskCompletionSource<IReadOnlyList<PartHealth>> asked;
        lock (_gate)
            asked = _checks[check];

        asked.SetResult(health);
    }

    /// <summary>
    /// Fails one check, by the order it was asked in, with this, as a driver that lost its hardware would.
    /// </summary>
    public void Fail(int check, Exception failure)
    {
        TaskCompletionSource<IReadOnlyList<PartHealth>> asked;
        lock (_gate)
            asked = _checks[check];

        asked.SetException(failure);
    }
}
