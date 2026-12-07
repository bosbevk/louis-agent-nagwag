using Nagwag.Devices.Contract.State;

namespace Nagwag.Devices.Service.Messages.GateLog.Holes;

/// <summary>A tool cut off by a change of state, and the state it was let in under.</summary>
public sealed record CallCutOffHoles(string Tool, OperatingState State);
