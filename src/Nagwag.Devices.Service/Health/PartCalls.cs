using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Messages.Health;
using Nagwag.Devices.Service.Messages.Health.Holes;

namespace Nagwag.Devices.Service.Health;

/// <summary>
/// The one way to a driver: whoever calls, a hardware fault the driver reports for a part of the call marks that part
/// down in the register at once, with the fault's code. Anything else that goes wrong marks nothing down.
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
    /// Marks the failed part down when the call holds it, and logs it once, as it changes the part. A fault named for
    /// another part is the driver's own mistake, so it is logged and marks nothing down.
    /// </summary>
    private void Note(IReadOnlyCollection<DevicePart> parts, PartFailedException failed)
    {
        if (!parts.Contains(failed.Part))
        {
            var callParts = string.Join(", ", parts.Select(part => part.Wire()));
            var mismatch = new FailedPartNotInCallHoles(failed.Part.Wire(), callParts);
            logger.LogWarning("{Warning}", MessageText.Format(HealthMessage.FailedPartNotInCall, mismatch));
            return;
        }

        if (register.MarkDown(failed.Part, failed.Reason))
            logger.LogWarning("{Down}", MarkedDown(failed));
    }

    /// <summary>
    /// The log's line for a mark-down: the part and the code, with the driver's own words on one clean line when it
    /// gave any. Only the device's own log reads them.
    /// </summary>
    private static string MarkedDown(PartFailedException failed)
    {
        var detail = DiagnosticText.From(failed.Detail);
        if (detail.Length == 0)
        {
            var down = new PartMarkedDownHoles(failed.Part.Wire(), failed.Reason.Wire());
            return MessageText.Format(HealthMessage.PartMarkedDown, down);
        }

        var saying = new PartMarkedDownSayingHoles(failed.Part.Wire(), failed.Reason.Wire(), detail);
        return MessageText.Format(HealthMessage.PartMarkedDownSaying, saying);
    }
}
