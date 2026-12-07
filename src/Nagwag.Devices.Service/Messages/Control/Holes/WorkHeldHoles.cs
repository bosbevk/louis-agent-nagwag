using Nagwag.Devices.Contract.State;

namespace Nagwag.Devices.Service.Messages.Control.Holes;

/// <summary>A state's own work held after its last failure: the state, and a short word of why.</summary>
public sealed record WorkHeldHoles(OperatingState State, string Error);
