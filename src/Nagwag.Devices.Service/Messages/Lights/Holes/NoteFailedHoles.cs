namespace Nagwag.Devices.Service.Messages.Lights.Holes;

/// <summary>A note's own line, and the failure that came with it, cleaned.</summary>
public sealed record NoteFailedHoles(string Line, string Error);
