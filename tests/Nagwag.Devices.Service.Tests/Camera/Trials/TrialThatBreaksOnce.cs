using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Qualification;

namespace Nagwag.Devices.Service.Tests.Camera.Trials;

/// <summary>A camera that always owes a trial, whose first one breaks with a failure no part is at fault for.</summary>
internal sealed class TrialThatBreaksOnce : IProvesAgain
{
    private int _taken;

    /// <summary>Always, so each look may take one.</summary>
    public bool IsTrialDue => true;

    /// <summary>Breaks the first time, and comes back every time after.</summary>
    public Task TakeTrialAsync(CancellationToken cancellationToken) =>
        Interlocked.Increment(ref _taken) == 1
            ? Task.FromException(new InvalidOperationException("nobody foresaw this"))
            : Task.CompletedTask;

    /// <summary>Keeps nothing, since every look finds a trial due already.</summary>
    public void KeepTimeout(IReadOnlyList<DevicePart> parts)
    {
    }
}
