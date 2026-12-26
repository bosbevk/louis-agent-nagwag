using Nagwag.Devices.Contract.Speech;

namespace Nagwag.Packs.Watch.Speaking.Voices.Profiles.Settings;

/// <summary>What a voice's own file says about it, once it is on this computer.</summary>
public sealed record InstalledVoice(int SampleRate, int Speakers)
{
    /// <summary>Whether it sounds at the rate the speaker plays.</summary>
    public bool IsAtOurRate => SampleRate == SpeechSound.SampleRate;
}
