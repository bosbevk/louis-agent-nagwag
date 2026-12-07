using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Service.Health.Failures;

namespace Nagwag.Devices.Service.Health;

/// <summary>
/// The one way to a driver: whoever calls, a hardware fault the driver reports for a part of the call marks that part
/// down in the register at once, with the fault's code, and reaches the caller as it is. A fault for a part the call
/// wasn't for reaches it as a misnamed fault instead, and anything else that goes wrong marks nothing down.
/// </summary>
public sealed class PartCalls(HealthRegister register)
{
    /// <summary>Runs a driver's call for these parts, and gives back what it answers.</summary>
    public async Task<TResult> RunAsync<TResult>(
        IReadOnlyCollection<DevicePart> parts, Func<CancellationToken, Task<TResult>> call,
        CancellationToken cancellationToken)
    {
        try
        {
            return await call(cancellationToken);
        }
        catch (PartFailedException failed)
        {
            // The register says whether the fault is the call's, and marks it down if it is; one that isn't is the
            // driver's broken word, not a part's fault, so no caller mistakes it for a part marked down.
            if (register.MarkDown(parts, failed) == FaultOwnership.OwnedByCall)
                throw;

            var misnamed = HealthLines.NotInCall(parts, failed);
            throw new MisnamedPartFaultException(misnamed, failed);
        }
    }

    /// <summary>Runs a driver's call for these parts that answers nothing.</summary>
    public Task RunAsync(
        IReadOnlyCollection<DevicePart> parts, Func<CancellationToken, Task> call,
        CancellationToken cancellationToken) =>
        RunAsync(parts, async token =>
        {
            await call(token);
            return true;
        }, cancellationToken);
}
