using Nagwag.Devices.Contract.State;

namespace Nagwag.Devices.Service.Messages.Control.Holes;

/// <summary>
/// A state's own work held after its last failure: the state, how often it failed, and the code of where.
/// </summary>
public sealed record WorkHeldHoles(OperatingState State, int Times, string Failure);
