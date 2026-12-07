namespace Nagwag.Devices.Service.Messages.Events.Holes;

/// <summary>An outcome for an event this camera never made: the event's id.</summary>
public sealed record UnknownEventHoles(string EventId);
