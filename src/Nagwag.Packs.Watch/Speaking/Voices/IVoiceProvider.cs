using Nagwag.Devices.Contract.Speech;
using Nagwag.Packs.Watch.Speaking.Voices.Failures;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles;

namespace Nagwag.Packs.Watch.Speaking.Voices;

/// <summary>Makes a sentence into sound, whole or not at all.</summary>
/// <remarks>
/// Strategy: each way of making a voice is one of these, so whoever asks never knows which one it has. Without it the
/// rules of who speaks when a voice fails would be mixed with how each one is reached.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0021-speech-is-made-on-the-main-computer.md">decision record 0021: speech is made on the main computer and sent as finished sound</seealso>
public interface IVoiceProvider
{
    /// <summary>
    /// Why this profile can't speak right now, known without trying, or none. It asks no other program and no web.
    /// </summary>
    VoiceFailure? FindWhyOut(VoiceProfile profile);

    /// <summary>
    /// The sentence as sound. It throws <see cref="VoiceFailedException"/> when it can't be made, and
    /// <see cref="OperationCanceledException"/>, with everything it started ended, when it is called off.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// These words can't be sent at all, so nothing was. Whoever asks refuses such words first.
    /// </exception>
    Task<SpeechSound> MakeAsync(VoiceProfile profile, string words, CancellationToken cancellationToken);
}
