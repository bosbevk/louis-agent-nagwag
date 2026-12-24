using Nagwag.Packs.Watch.Speaking.Voices.Profiles;

namespace Nagwag.Packs.Watch.Speaking.Voices.Failures;

/// <summary>A voice that made no sound for a sentence, why, and the status its service answered, if one did.</summary>
public sealed record FailedVoice(VoiceProfile Profile, VoiceFailure Why, int? StatusCode);
