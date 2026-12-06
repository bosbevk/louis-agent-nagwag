namespace Nagwag.Devices.Emulators.Speech;

/// <summary>One utterance the pretend speaker was asked to say, and the volume it was said at, in percent.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record Utterance(string Text, int VolumePercent);
