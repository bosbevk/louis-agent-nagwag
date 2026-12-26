using Nagwag.Devices.Contract.Speech;

namespace Nagwag.Devices.Emulators.Speech;

/// <summary>
/// One sound the pretend speaker played, the volume it was played at, in percent, and whether it was heard to its end.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record PlayedSound(SpeechSound Sound, int VolumePercent, bool WasWhole);
