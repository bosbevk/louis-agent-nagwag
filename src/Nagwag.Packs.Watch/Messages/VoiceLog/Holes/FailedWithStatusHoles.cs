namespace Nagwag.Packs.Watch.Messages.VoiceLog.Holes;

/// <summary>A voice whose service said no: its short name, why as a code, and the status it answered.</summary>
public sealed record FailedWithStatusHoles(string Profile, string Why, int Status);
