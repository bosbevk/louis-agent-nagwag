using Nagwag.Packs.Watch.Speaking;
using Nagwag.Packs.Watch.Speaking.Voices;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles.Settings;

namespace Nagwag.Packs.Watch.Tests.Speaking.Voices.Profiles;

/// <summary>The settings' choice becomes one whole voice for each language, its stand-in with it.</summary>
public class ChosenVoicesTests
{
    private const string MadeUpKey = "a-made-up-key";

    /// <summary>Each language has the voice chosen for it, whole, with the stand-in itself and not its name.</summary>
    [Test]
    public void EachLanguage_HasTheVoiceChosenForIt_WithItsStandIn()
    {
        var piper4 = new VoiceProfile("piper4", VoiceProviderName.Piper, "af_ZA-google-medium",
            SpokenLanguage.Afrikaans, Speaker: 3, StandIn: null);
        var willem = new VoiceProfile("willem", VoiceProviderName.Azure, "af-ZA-WillemNeural",
            SpokenLanguage.Afrikaans, Speaker: null, piper4);
        var cori = new VoiceProfile("cori", VoiceProviderName.Piper, "en_GB-cori-medium",
            SpokenLanguage.English, Speaker: null, StandIn: null);
        var leah = new VoiceProfile("leah", VoiceProviderName.Azure, "en-ZA-LeahNeural",
            SpokenLanguage.English, Speaker: null, cori);

        var voices = ChosenVoices.From(Choosing("willem", "leah"));

        Assert.Multiple(() =>
        {
            Assert.That(voices.Of(SpokenLanguage.Afrikaans), Is.EqualTo(willem));
            Assert.That(voices.Of(SpokenLanguage.English), Is.EqualTo(leah));
        });
    }

    /// <summary>
    /// A name is found in any mix of capitals, a stand-in's too, and the voice keeps the name the list gives it.
    /// </summary>
    [Test]
    public void ANameInOtherCapitals_IsFound_AndKeepsTheListsOwn()
    {
        var voice = ChosenVoices.From(Choosing("willem", "LUKE")).Of(SpokenLanguage.English);

        Assert.Multiple(() =>
        {
            Assert.That(voice.Name, Is.EqualTo("luke"));
            Assert.That(voice.StandIn?.Name, Is.EqualTo("cori"));
        });
    }

    /// <summary>A Piper voice can be the chosen one, and then nobody stands in for it.</summary>
    [Test]
    public void AChosenPiperVoice_HasNoStandIn()
    {
        var voice = ChosenVoices.From(Choosing("piper4", "leah")).Of(SpokenLanguage.Afrikaans);

        Assert.Multiple(() =>
        {
            Assert.That(voice.Name, Is.EqualTo("piper4"));
            Assert.That(voice.StandIn, Is.Null);
        });
    }

    /// <summary>A pretend voice needs no more than a provider and a language: what is null or blank is none.</summary>
    [Test]
    public void ASettingLeftNullOrBlank_IsNone()
    {
        var tone = new VoiceProfile("tone", VoiceProviderName.Pretend, "", SpokenLanguage.English, Speaker: null,
            StandIn: null);

        var voice = ChosenVoices.From(Choosing("willem", "tone")).Of(SpokenLanguage.English);

        Assert.That(voice, Is.EqualTo(tone));
    }

    /// <summary>A setting that can't be read is never guessed, so nobody gets a voice by mistake.</summary>
    [TestCase("", "english", null)]
    [TestCase("azur", "english", null)]
    [TestCase("pretend", "", null)]
    [TestCase("pretend", "english", "x")]
    public void ASettingThatCantBeRead_IsNeverGuessed(string provider, string language, string? speaker)
    {
        var options = Choosing("willem", "leah");
        options.Profiles["leah"] = new VoiceProfileOptions
        {
            Provider = provider,
            Language = language,
            Speaker = speaker
        };

        Assert.That(() => ChosenVoices.From(options), Throws.ArgumentException);
    }

    /// <summary>
    /// A chosen voice or a stand-in that isn't on the list is refused without its name, since a key may have been
    /// pasted there.
    /// </summary>
    [TestCase(MadeUpKey, "cori")]
    [TestCase("leah", MadeUpKey)]
    public void ANameThatIsntListed_IsNeverRepeated(string english, string leahsStandIn)
    {
        var options = Choosing("willem", english);
        options.Profiles["leah"] = Azure("en-ZA-LeahNeural", "english", leahsStandIn);

        var refusal = Assert.Throws<ArgumentException>(() => ChosenVoices.From(options));

        Assert.That(refusal.ToString(), Does.Not.Contain(MadeUpKey));
    }

    /// <summary>
    /// A settings file can list a voice under no name at all, and leaving a choice blank doesn't choose that one.
    /// </summary>
    [Test]
    public void ABlankChoice_DoesntFindAVoiceWithNoName()
    {
        var options = Choosing("willem", "");
        options.Profiles[""] = Azure("en-ZA-LeahNeural", "english", "cori");

        Assert.That(() => ChosenVoices.From(options), Throws.ArgumentException);
    }

    /// <summary>The key to Azure isn't in the settings' own text, so logging them can't show it.</summary>
    [Test]
    public void TheSettingsOwnText_LeavesOutTheKey()
    {
        var options = new VoiceOptions { Azure = new AzureVoiceOptions { SpeechKey = MadeUpKey } };

        Assert.That(options.ToString(), Does.Contain(nameof(VoiceOptions.Azure)).And.Not.Contain(MadeUpKey));
    }

    /// <summary>
    /// Settings with six voices on the list and these two chosen. Luke's own words are written in other capitals, and
    /// the pretend voice leaves out what it doesn't need.
    /// </summary>
    private static VoiceOptions Choosing(string afrikaans, string english) => new()
    {
        Afrikaans = afrikaans,
        English = english,
        Profiles = new Dictionary<string, VoiceProfileOptions>
        {
            ["willem"] = Azure("af-ZA-WillemNeural", "afrikaans", "piper4"),
            ["piper4"] = Piper("af_ZA-google-medium", "afrikaans", speaker: "3"),
            ["leah"] = Azure("en-ZA-LeahNeural", "english", "cori"),
            ["luke"] = Azure("en-ZA-LukeNeural", "English", "Cori"),
            ["cori"] = Piper("en_GB-cori-medium", "english", speaker: null),
            ["tone"] = new()
            {
                Provider = "pretend",
                // A null in a settings file arrives as one, over the setting's own default.
                Voice = null!,
                Language = "english",
                Speaker = " ",
                StandIn = " "
            }
        }
    };

    /// <summary>An Azure voice as the settings write it.</summary>
    private static VoiceProfileOptions Azure(string voice, string language, string standIn) => new()
    {
        Provider = "azure",
        Voice = voice,
        Language = language,
        StandIn = standIn
    };

    /// <summary>A Piper voice as the settings write it.</summary>
    private static VoiceProfileOptions Piper(string voice, string language, string? speaker) => new()
    {
        Provider = "piper",
        Voice = voice,
        Language = language,
        Speaker = speaker
    };
}
