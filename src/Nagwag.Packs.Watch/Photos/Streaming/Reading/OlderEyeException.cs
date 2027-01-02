namespace Nagwag.Packs.Watch.Photos.Streaming.Reading;

/// <summary>
/// The Eye's program is older than this one, and leaves out something this one must know of each photo. Asking again
/// doesn't help until the Eye is updated.
/// </summary>
internal sealed class OlderEyeException() : Exception(null);
