using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Qualification;

namespace Nagwag.Devices.Service.Tests.Camera.Trials;

/// <summary>
/// A camera that always owes a trial. Each breaks with a failure no part is at fault for, but for the one that comes
/// back.
/// </summary>
internal sealed class TrialsThatBreak : IProvesAgain
{
    /// <summary>The trial that comes back.</summary>
    public const int ComesBackAt = 4;

    private int _taken;

    /// <summary>Always, so each look may take one.</summary>
    public bool IsTrialDue => true;

    /// <summary>Breaks, or comes back when it is that trial's turn.</summary>
    public Task TakeTrialAsync(CancellationToken cancellationToken) =>
        Interlocked.Increment(ref _taken) == ComesBackAt
            ? Task.CompletedTask
            : Task.FromException(new InvalidOperationException("nobody foresaw this"));

    /// <summary>Keeps nothing, since every look finds a trial due already.</summary>
    public void KeepTimeout(IReadOnlyList<DevicePart> parts)
    {
    }
}
