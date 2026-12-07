using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Service.Health;

/// <summary>
/// The one way to a driver: whoever calls, a hardware fault the driver reports for a part of the call marks that part
/// down in the register at once, with the fault's code. Anything else that goes wrong marks nothing down.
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
            // The register takes the mark-down, and logs it once, as it changes the part.
            register.MarkDown(parts, failed);
            throw;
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
