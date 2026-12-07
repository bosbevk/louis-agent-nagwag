using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Service.Messages.Health;
using Nagwag.Devices.Service.Messages.Health.Holes;

namespace Nagwag.Devices.Service.Health;

/// <summary>
/// The one way to a driver: whoever calls, a hardware fault the driver reports for a part of the call marks that part
/// down in the register at once. Anything else that goes wrong marks nothing down.
/// </summary>
public sealed class PartCalls(HealthRegister register, ILogger<PartCalls> logger)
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
            Note(parts, failed);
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

    /// <summary>
    /// Marks the failed part down when the call holds it. A fault named for another part is the driver's own mistake,
    /// so it is logged and marks nothing down.
    /// </summary>
    private void Note(IReadOnlyCollection<DevicePart> parts, PartFailedException failed)
    {
        if (parts.Contains(failed.Part))
        {
            register.MarkDown(failed.Part, failed.Reason);
            return;
        }

        var callParts = string.Join(", ", parts.Select(part => part.Wire()));
        var mismatch = new FailedPartNotInCallHoles(failed.Part.Wire(), callParts);
        logger.LogWarning("{Warning}", MessageText.Format(HealthMessage.FailedPartNotInCall, mismatch));
    }
}
