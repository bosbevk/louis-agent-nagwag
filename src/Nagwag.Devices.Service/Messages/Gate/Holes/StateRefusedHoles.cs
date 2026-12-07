using Nagwag.Devices.Contract.State;

namespace Nagwag.Devices.Service.Messages.Gate.Holes;

/// <summary>A call the camera's state doesn't allow: the tool's wire name and the state.</summary>
public sealed record StateRefusedHoles(string Tool, OperatingState State);
