namespace Nagwag.Packs.Watch.Messages.VoiceSettings.Holes;

/// <summary>A setting refused as a program started: its whole name, and why. Never what it held.</summary>
public sealed record RefusedHoles(string Setting, string Why);
