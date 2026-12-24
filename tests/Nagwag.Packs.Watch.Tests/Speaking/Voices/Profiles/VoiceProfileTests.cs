using Nagwag.Packs.Watch.Speaking;
using Nagwag.Packs.Watch.Speaking.Voices;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles;

namespace Nagwag.Packs.Watch.Tests.Speaking.Voices.Profiles;

/// <summary>What a voice's profile works out from the name its provider gave the voice.</summary>
public class VoiceProfileTests
{
    /// <summary>
    /// A voice speaks the language its name starts with, whichever provider named it, and a multilingual one speaks
    /// any.
    /// </summary>
    [TestCase("af-ZA-WillemNeural", SpokenLanguage.Afrikaans)]
    [TestCase("af_ZA-google-medium", SpokenLanguage.Afrikaans)]
    [TestCase("en-KE-AsiliaNeural", SpokenLanguage.English)]
    [TestCase("en_US-joe-medium", SpokenLanguage.English)]
    [TestCase("en-GB-AdaMultilingualNeural", SpokenLanguage.Afrikaans)]
    public void AVoiceOfItsLanguage_SpeaksIt(string voice, SpokenLanguage language) =>
        Assert.That(Profile(voice, language).SpeaksItsLanguage, Is.True);

    /// <summary>
    /// A voice of another language doesn't, nor does one whose name only happens to start with the same two letters.
    /// </summary>
    [TestCase("en-ZA-LeahNeural", SpokenLanguage.Afrikaans)]
    [TestCase("af_ZA-google-medium", SpokenLanguage.English)]
    [TestCase("ennio-medium", SpokenLanguage.English)]
    public void AVoiceOfAnotherLanguage_DoesNot(string voice, SpokenLanguage language) =>
        Assert.That(Profile(voice, language).SpeaksItsLanguage, Is.False);

    /// <summary>A voice is multilingual when its name says so, and only then.</summary>
    [TestCase("en-GB-OllieMultilingualNeural", true)]
    [TestCase("en-GB-SoniaNeural", false)]
    public void AVoice_IsMultilingual_WhenItsNameSaysSo(string voice, bool isMultilingual) =>
        Assert.That(Profile(voice, SpokenLanguage.English).IsMultilingual, Is.EqualTo(isMultilingual));

    /// <summary>A profile for this voice, listed for this language.</summary>
    private static VoiceProfile Profile(string voice, SpokenLanguage language) =>
        new("tested", VoiceProviderName.Azure, voice, language, Speaker: null, StandIn: null);
}
