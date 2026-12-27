using Nagwag.Devices.Contract.State;

namespace Nagwag.Devices.Service.Messages.Events.Holes;

/// <summary>
/// An event the camera opened: its id, the state it was noticed in, and the sensors that noticed it, by their wire
/// names.
/// </summary>
public sealed record EventOpenedHoles(string EventId, OperatingState State, string NoticedBy);
