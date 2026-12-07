using Nagwag.Devices.Contract.State;

namespace Nagwag.Devices.Service.Messages.Control.Holes;

/// <summary>
/// A state's own work that failed with no part at fault: the state, the code of where it failed, and a short, clean
/// word of why.
/// </summary>
public sealed record WorkFailedHoles(OperatingState State, string Failure, string Error);
