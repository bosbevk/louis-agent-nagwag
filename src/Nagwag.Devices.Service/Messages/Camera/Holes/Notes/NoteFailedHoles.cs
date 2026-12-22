namespace Nagwag.Devices.Service.Messages.Camera.Holes.Notes;

/// <summary>A note's own line, and what came with the failure, cleaned.</summary>
public sealed record NoteFailedHoles(string Line, string Error);
