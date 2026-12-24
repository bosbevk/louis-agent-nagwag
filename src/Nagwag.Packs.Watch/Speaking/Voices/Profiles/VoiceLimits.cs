using Nagwag.Devices.Contract.Speech;

namespace Nagwag.Packs.Watch.Speaking.Voices.Profiles;

/// <summary>
/// How long each provider may take to make a sentence's sound, how long that sound may last, and how long a Piper that
/// was ended may take to go.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0021-speech-is-made-on-the-main-computer.md">decision record 0021: speech is made on the main computer and sent as finished sound</seealso>
public sealed record VoiceLimits(TimeSpan Azure, TimeSpan Piper, TimeSpan LongestSound, TimeSpan ReapBound)
{
    // Where the default times come from: for about 200 letters Azure took 2.34 s and Piper at most 1.48 s, measured by
    // hand, and the Eye plays 15 s. The 2 s for a Piper to go is picked, not measured.

    /// <summary>The limits a program runs with.</summary>
    public static VoiceLimits Default { get; } = new(
        Azure: TimeSpan.FromSeconds(4), Piper: TimeSpan.FromSeconds(5), LongestSound: TimeSpan.FromSeconds(15),
        ReapBound: TimeSpan.FromSeconds(2));

    /// <summary>The most bytes a sound of the longest length has, its header with them.</summary>
    public int MostWavBytes =>
        SpeechSound.HeaderBytes + (int)(LongestSound.TotalSeconds * SpeechSound.BytesPerSecond);

    /// <summary>How long this provider may take. The pretend one gets Piper's time.</summary>
    public TimeSpan For(VoiceProviderName provider) => provider switch
    {
        VoiceProviderName.Azure => Azure,
        VoiceProviderName.Piper or VoiceProviderName.Pretend => Piper,
        _ => throw new ArgumentOutOfRangeException(nameof(provider), provider, null)
    };
}
