namespace Nagwag.Packs.Watch.Messages.VoiceLog.Holes;

/// <summary>A voice that made no sound: its short name, and why as a code.</summary>
public sealed record FailedHoles(string Profile, string Why);
