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
    CancellationToken Lease);
