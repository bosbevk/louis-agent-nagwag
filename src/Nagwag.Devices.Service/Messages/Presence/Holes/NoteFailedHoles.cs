namespace Nagwag.Devices.Service.Messages.Presence.Holes;

/// <summary>A presence note's own line, and the failure that came with it, cleaned.</summary>
public sealed record NoteFailedHoles(string Line, string Error);
