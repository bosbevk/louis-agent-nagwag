using Nagwag.Devices.Contract.State;

namespace Nagwag.Devices.Service.Messages.Control.Holes.Lights;

/// <summary>The state whose lights work failed with no part at fault, and a short, clean word of why.</summary>
public sealed record LightsWorkFailedHoles(OperatingState State, string Error);
