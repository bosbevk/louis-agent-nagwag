using Nagwag.Devices.Contract.State;

namespace Nagwag.Devices.Service.Messages.Control.Holes;

/// <summary>A state's own work that failed with no part at fault: the state, and a short word of why.</summary>
public sealed record WorkFailedHoles(OperatingState State, string Error);
