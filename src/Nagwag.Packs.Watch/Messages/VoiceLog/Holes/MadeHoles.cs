namespace Nagwag.Packs.Watch.Messages.VoiceLog.Holes;

/// <summary>
/// A sentence made: the voice's short name, how many characters it had, and how long the sound is and took to make.
/// </summary>
public sealed record MadeHoles(string Profile, int Characters, long SoundMs, long MadeInMs);
