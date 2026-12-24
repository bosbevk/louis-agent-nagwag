namespace Nagwag.Packs.Watch.Speaking.Voices.Failures;

/// <summary>
/// A voice that made no sound, with why as a code, the web's status when a service refused, and the failure underneath
/// if there was one. It carries no text of ours.
/// </summary>
public sealed class VoiceFailedException(VoiceFailure why, int? statusCode = null, Exception? failure = null)
    : Exception(null, failure)
{
    /// <summary>Why there is no sound.</summary>
    public VoiceFailure Why { get; } = why;

    /// <summary>The status the provider's service answered, or none when it isn't a service's refusal.</summary>
    public int? StatusCode { get; } = statusCode;
}
