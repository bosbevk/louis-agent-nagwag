namespace Nagwag.Devices.Service.State;

/// <summary>
/// What a call was admitted under: the generation of the camera's state when the gate let it in, and that state's
/// lease, whose token is cancelled when the state ends. Work that starts later checks the generation is still the
/// current one, and stops when the lease is cancelled.
/// </summary>
public sealed record StateTicket(long Generation, CancellationToken Lease);
