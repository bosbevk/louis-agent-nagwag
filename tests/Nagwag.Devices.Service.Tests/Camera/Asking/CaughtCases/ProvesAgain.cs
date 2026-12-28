using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Qualification;

namespace Nagwag.Devices.Service.Tests.Camera.Asking.CaughtCases;

/// <summary>A caught case, never asked: it holds nothing, and is itself something that takes a trial.</summary>
internal abstract class ProvesAgain : IProvesAgain
{
    /// <inheritdoc />
    public abstract bool IsTrialDue { get; }

    /// <inheritdoc />
    public abstract Task<bool> TakeTrialAsync(CancellationToken cancellationToken);

    /// <inheritdoc />
    public abstract void KeepTimeout(IReadOnlyList<DevicePart> parts);
}
