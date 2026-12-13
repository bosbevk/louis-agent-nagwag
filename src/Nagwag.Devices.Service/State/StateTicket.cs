using Nagwag.Devices.Contract.State;

namespace Nagwag.Devices.Service.State;

/// <summary>
/// What a call was admitted under: the camera's state when the gate let it in, with that state's generation, its
/// lease, whose token is cancelled when the state ends, and when the state began. Work that starts later checks the
/// generation is still the current one, and stops when the lease is cancelled.
/// </summary>
public sealed record StateTicket(
    long Generation,
    OperatingState State,
    DateTimeOffset Since,
    CancellationToken Lease)
{
    /// <summary>
    /// Whether this failure is the end of the ticket's state: its lease cancelled, or a cancellation on that lease,
    /// which a turn throws for a state already changed in the moment before the old lease is cancelled.
    /// </summary>
    public bool IsEndedBy(Exception failure) =>
        Lease.IsCancellationRequested ||
        (failure is OperationCanceledException cancelled && cancelled.CancellationToken == Lease);
}
