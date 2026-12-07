using Nagwag.Devices.Contract.State;

namespace Nagwag.Devices.Service.Messages.Control.Holes;

/// <summary>A state's own work held after its last failure: the state, and the code of where it failed.</summary>
public sealed record WorkHeldHoles(OperatingState State, string Failure);
