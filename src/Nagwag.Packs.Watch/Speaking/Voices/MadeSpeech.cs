using Nagwag.Devices.Contract.Speech;
using Nagwag.Packs.Watch.Speaking.Voices.Failures;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles;

namespace Nagwag.Packs.Watch.Speaking.Voices;

/// <summary>
/// What came of one sentence: the sound and who spoke it, or neither, and each voice that failed first, in order.
/// </summary>
public sealed record MadeSpeech(SpeechSound? Sound, VoiceProfile? SpokenBy, IReadOnlyList<FailedVoice> Failed);
