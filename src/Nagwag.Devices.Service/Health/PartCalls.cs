using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Service.Health.Failures;
using Nagwag.Devices.Service.Health.TimedOut;

namespace Nagwag.Devices.Service.Health;

/// <summary>
/// The one way to a driver: whoever calls, a hardware fault the driver reports for a part of the call marks that part
/// down in the register at once, with the fault's code, and reaches the caller as it is. A fault for a part the call
/// wasn't for reaches it as a misnamed fault instead, and anything else that goes wrong marks nothing down.
/// </summary>
public sealed class PartCalls(HealthRegister register, OverdueCalls overdue, IProvesAgain? camera)
{
    /// <summary>
    /// Runs a driver's call for these parts within a deadline, and gives back what it answers. A call that misses it,
    /// or is refused while an earlier one to the same parts still runs past its own, marks the parts down as
    /// driver_timed_out until a later check answers for them, and the camera is told; a fault it gives later still
    /// marks its part down.
    /// </summary>
    public async Task<TResult> RunAsync<TResult>(
        IReadOnlyList<DevicePart> parts, Func<CancellationToken, Task<TResult>> call, TimeSpan deadline,
        CallerRelease release, CancellationToken cancellationToken)
    {
        try
        {
            // The fault is settled inside the flight, on the driver's own task, so a fault that comes after the caller
            // left, or after the deadline, still marks its part down.
            return await overdue.RunAsync(parts, token => RunAsync(parts, call, token), deadline, release,
                cancellationToken);
        }
        catch (DriverTimedOutException)
        {
            // The camera is told before the mark: a check begun earlier is too old to undo the mark, and one begun
            // after it finds a driver that knows already.
            camera?.KeepTimeout(parts);

            // A plain mark-down, not the hold a timed-out qualification keeps: the next check that answers for the
            // parts clears it. A camera that was told answers down until a still comes back.
            foreach (var part in parts)
                register.MarkDown(part, PartReason.DriverTimedOut);
            throw;
        }
    }

    /// <summary>Runs a driver's call for these parts that answers nothing, within a deadline.</summary>
    public Task RunAsync(
        IReadOnlyList<DevicePart> parts, Func<CancellationToken, Task> call, TimeSpan deadline, CallerRelease release,
        CancellationToken cancellationToken) =>
        RunAsync(parts, async token =>
        {
            await call(token);
            return true;
        }, deadline, release, cancellationToken);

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
