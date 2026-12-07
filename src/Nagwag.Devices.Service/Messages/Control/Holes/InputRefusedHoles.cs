using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Messages.Control.Holes;

/// <summary>An input the table has no row for: the state the camera is in, and what came.</summary>
public sealed record InputRefusedHoles(OperatingState State, InputKind Input);
