namespace Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Arguments;

/// <summary>A value of the wrong kind: its full name, the kind it has to be, and what was sent.</summary>
public sealed record ValueWrongKindHoles(string Name, string Kind, string Sent);
