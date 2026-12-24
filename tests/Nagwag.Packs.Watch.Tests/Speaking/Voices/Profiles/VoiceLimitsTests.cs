using Nagwag.Packs.Watch.Speaking.Voices;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles;

namespace Nagwag.Packs.Watch.Tests.Speaking.Voices.Profiles;

/// <summary>How long each voice may take, and how long a sentence may sound.</summary>
public class VoiceLimitsTests
{
    /// <summary>Azure gets 4 seconds and Piper 5, and the pretend voice as long as Piper.</summary>
    [TestCase(VoiceProviderName.Azure, 4)]
    [TestCase(VoiceProviderName.Piper, 5)]
    [TestCase(VoiceProviderName.Pretend, 5)]
    public void EachProvider_HasItsTime(VoiceProviderName provider, int seconds) =>
        Assert.That(VoiceLimits.Default.For(provider), Is.EqualTo(TimeSpan.FromSeconds(seconds)));

    /// <summary>A sentence may sound for 15 seconds, the longest the Eye plays.</summary>
    [Test]
    public void ASentence_MaySoundForFifteenSeconds() =>
        Assert.That(VoiceLimits.Default.LongestSound, Is.EqualTo(TimeSpan.FromSeconds(15)));

    /// <summary>The longest sound, header and all, as the most bytes a voice is read for.</summary>
    [TestCase(15, 661_544)]
    [TestCase(1, 44_144)]
    public void TheMostBytes_AreThoseOfTheLongestSound(int seconds, int bytes)
    {
        var limits = VoiceLimits.Default with { LongestSound = TimeSpan.FromSeconds(seconds) };

        Assert.That(limits.MostWavBytes, Is.EqualTo(bytes));
    }
}
