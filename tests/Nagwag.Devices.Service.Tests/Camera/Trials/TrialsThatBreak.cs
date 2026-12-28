using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Qualification;

namespace Nagwag.Devices.Service.Tests.Camera.Trials;

/// <summary>
/// A camera that always owes a trial. Each breaks with a failure no part is at fault for, but for one that finds
/// something in its way and takes no photo, and the one that comes back.
/// </summary>
internal sealed class TrialsThatBreak : IProvesAgain
{
    /// <summary>The trial that takes no photo.</summary>
    public const int TakesNoneAt = 2;

    /// <summary>The trial that comes back.</summary>
    public const int ComesBackAt = 4;

    private int _taken;

    /// <summary>Always, so each look may take one.</summary>
    public bool IsTrialDue => true;

    /// <summary>Breaks, takes no photo or comes back, whichever is that trial's turn.</summary>
    public Task<bool> TakeTrialAsync(CancellationToken cancellationToken) => Interlocked.Increment(ref _taken) switch
    {
        TakesNoneAt => Task.FromResult(false),
        ComesBackAt => Task.FromResult(true),
        _ => Task.FromException<bool>(new InvalidOperationException("nobody foresaw this"))
    };

    /// <summary>Keeps nothing, since every look finds a trial due already.</summary>
    public void KeepTimeout(IReadOnlyList<DevicePart> parts)
    {
    }
}
