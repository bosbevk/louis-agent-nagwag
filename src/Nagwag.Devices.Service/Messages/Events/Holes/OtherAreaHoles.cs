namespace Nagwag.Devices.Service.Messages.Events.Holes;

/// <summary>
/// An outcome naming another area than its event's: the event's id, the area named and the event's own.
/// </summary>
public sealed record OtherAreaHoles(string EventId, string Area, string EventArea);
