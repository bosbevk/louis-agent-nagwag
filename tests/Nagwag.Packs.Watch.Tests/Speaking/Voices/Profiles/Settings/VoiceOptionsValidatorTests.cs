using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Speech;
using Nagwag.Packs.Watch.Messages.VoiceSettings;
using Nagwag.Packs.Watch.Messages.VoiceSettings.Holes;
using Nagwag.Packs.Watch.Speaking;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles.Settings;

namespace Nagwag.Packs.Watch.Tests.Speaking.Voices.Profiles.Settings;

/// <summary>
/// Settings that can't work are refused as a program starts, each by its whole name and never with what it held.
/// </summary>
public class VoiceOptionsValidatorTests
{
    private const string MadeUpKey = "a-made-up-key";

    /// <summary>A stand-in that speaks the other language stops the start, and the words say where to look.</summary>
    [Test]
    public void AStandInOfAnotherLanguage_StopsTheStart_AndNamesTheSetting()
    {
        var options = WithProfile("leah", leah => leah with { StandIn = "piper4" });

        Assert.That(FindRefusals(options), Is.EqualTo(new[]
        {
            "Voice:Profiles:leah:StandIn: The voice that stands in is listed for the other language."
        }));
    }

    /// <summary>A list with nothing wrong passes, and the voices can be chosen from it.</summary>
    [Test]
    public void AGoodList_Passes_AndCanBeChosenFrom()
    {
        var options = GoodList();

        Assert.Multiple(() =>
        {
            Assert.That(FindRefusals(options), Is.Empty);
            Assert.That(ChosenVoices.From(options).Of(SpokenLanguage.English).Name, Is.EqualTo("leah"));
        });
    }

    /// <summary>One mistake is refused once, for its own reason and by the setting's whole name.</summary>
    [TestCaseSource(nameof(Mistakes))]
    public void AMistake_IsRefusedOnce_ForItsReason(VoiceOptions options, string setting, VoiceSettingsMessage why) =>
        Assert.That(FindRefusals(options), Is.EqualTo(new[] { Refusal(setting, why) }));

    /// <summary>Several mistakes are all named at once, so nobody has to start the program once for each.</summary>
    [Test]
    public void SeveralMistakes_AreAllNamed()
    {
        var options = WithProfile("leah", leah => leah with { StandIn = "nobody" }) with
        {
            Afrikaans = "",
            Azure = new AzureVoiceOptions { Region = "" }
        };

        Assert.That(FindRefusals(options), Is.EquivalentTo(new[]
        {
            Refusal("Voice:Afrikaans", VoiceSettingsMessage.ChoiceNotAVoice),
            Refusal("Voice:Profiles:leah:StandIn", VoiceSettingsMessage.StandInUnknown),
            Refusal("Voice:Azure:Region", VoiceSettingsMessage.RegionNotPlain)
        }));
    }

    /// <summary>A null in a settings file is a blank: a setting that is needed is refused, any other passes.</summary>
    [TestCaseSource(nameof(Nulls))]
    public void ANull_IsABlank(VoiceOptions options, string[] refusals) =>
        Assert.That(FindRefusals(options), Is.EqualTo(refusals));

    /// <summary>
    /// A voice listed with nothing in it is told what every voice needs, and nothing that hangs on its provider.
    /// </summary>
    [Test]
    public void AVoiceWithNothingInIt_IsRefusedForItsProviderAndItsLanguage()
    {
        // A null or empty block in a settings file arrives as this.
        var options = WithProfile("tone", _ => new VoiceProfileOptions());

        Assert.That(FindRefusals(options), Is.EqualTo(new[]
        {
            Refusal("Voice:Profiles:tone:Provider", VoiceSettingsMessage.ProviderUnknown),
            Refusal("Voice:Profiles:tone:Language", VoiceSettingsMessage.LanguageUnknown)
        }));
    }

    /// <summary>Capitals are no mistake in a region's name, and neither is a longer one than Azure has today.</summary>
    [TestCase("SouthAfricaNorth")]
    [TestCase("abcdefghijklmnopqrstuvwx")]
    public void ARegionThatCouldBeAzures_Passes(string region) =>
        Assert.That(FindRefusals(InRegion(region)), Is.Empty);

    /// <summary>
    /// A key may hold any letter, digit or mark that can travel as it is, and one left blank is only a missing one.
    /// </summary>
    [TestCase("!a-made-up-key~")]
    [TestCase(" ")]
    public void AKeyThatCouldBeAzures_Passes(string key) => Assert.That(FindRefusals(WithKey(key)), Is.Empty);

    /// <summary>
    /// A Piper voice is looked for only when its name can't lead out of the voices' folder and is of its language.
    /// </summary>
    [TestCase(@"..\x")]
    [TestCase("af_ZA-other-medium")]
    public void AVoiceWithAWrongName_IsNeverLookedFor(string voice)
    {
        List<string> lookedFor = [];
        var validator = new VoiceOptionsValidator((_, name) =>
        {
            lookedFor.Add(name);
            return null;
        });

        validator.Validate(Options.DefaultName, WithProfile("cori", cori => cori with { Voice = voice }));

        // The other Piper voice shows that looking works at all.
        Assert.That(lookedFor, Is.EqualTo(new[] { "af_ZA-google-medium" }));
    }

    /// <summary>A Piper voice is looked for only when the voices' folder is a full path on this computer.</summary>
    [TestCase("")]
    [TestCase("voices")]
    [TestCase("//another-pc/share/voices")]
    public void WithNoFullFolder_NoVoiceIsLookedFor(string folder)
    {
        var isAsked = false;
        var validator = new VoiceOptionsValidator((_, _) =>
        {
            isAsked = true;
            return null;
        });
        var options = GoodList() with { Piper = new PiperVoiceOptions { VoicesFolder = folder } };

        validator.Validate(Options.DefaultName, options);

        Assert.That(isAsked, Is.False);
    }

    /// <summary>Speakers are counted from 0, so speaker 3 is the last of four and one too many for three.</summary>
    [TestCase(4, null)]
    [TestCase(3, VoiceSettingsMessage.SpeakerTooHigh)]
    public void ASpeaker_IsOneTheVoiceHas(int speakers, VoiceSettingsMessage? why)
    {
        var refusals = FindRefusals(GoodList(), new InstalledVoice(SpeechSound.SampleRate, speakers));

        string[] expected = why is null ? [] : [Refusal("Voice:Profiles:piper4:Speaker", why.Value)];
        Assert.That(refusals, Is.EqualTo(expected));
    }

    /// <summary>A Piper voice that sounds at another rate than the Eye plays is refused.</summary>
    [Test]
    public void AVoiceAtAnotherRate_IsRefused()
    {
        var refusals = FindRefusals(GoodList(), new InstalledVoice(SampleRate: 16_000, Speakers: 9));

        Assert.That(refusals, Is.EquivalentTo(new[]
        {
            Refusal("Voice:Profiles:piper4:Voice", VoiceSettingsMessage.RateNotOurs),
            Refusal("Voice:Profiles:cori:Voice", VoiceSettingsMessage.RateNotOurs)
        }));
    }

    /// <summary>A key pasted into any setting is in none of the words, whatever they refuse.</summary>
    [TestCaseSource(nameof(PastedKeys))]
    public void WhatASettingHeld_IsNeverRepeated(VoiceOptions options)
    {
        var refusals = FindRefusals(options);

        Assert.Multiple(() =>
        {
            Assert.That(refusals, Is.Not.Empty);
            Assert.That(refusals, Has.None.Contains(MadeUpKey));
        });
    }

    /// <summary>One thing wrong each time, the setting it is in, and why it is refused.</summary>
    private static IEnumerable<TestCaseData> Mistakes()
    {
        yield return Mistake(GoodList() with { Afrikaans = "nobody" }, "Voice:Afrikaans",
            VoiceSettingsMessage.ChoiceNotAVoice);
        yield return Mistake(GoodList() with { English = " " }, "Voice:English", VoiceSettingsMessage.ChoiceNotAVoice);
        yield return Mistake(GoodList() with { English = "willem" }, "Voice:English",
            VoiceSettingsMessage.ChoiceOfAnotherLanguage);

        yield return InProfile("tone", tone => tone with { Provider = "" }, "Provider",
            VoiceSettingsMessage.ProviderUnknown);
        yield return InProfile("tone", tone => tone with { Language = "dutch" }, "Language",
            VoiceSettingsMessage.LanguageUnknown);

        yield return InProfile("leah", leah => leah with { Voice = "" }, "Voice", VoiceSettingsMessage.VoiceNotPlain);
        yield return InProfile("leah", leah => leah with { Voice = "en-ZA-Leah/Neural" }, "Voice",
            VoiceSettingsMessage.VoiceNotPlain);
        yield return InProfile("leah", leah => leah with { Voice = "af-ZA-AdriNeural" }, "Voice",
            VoiceSettingsMessage.VoiceOfAnotherLanguage);

        yield return InProfile("leah", leah => leah with { StandIn = " " }, "StandIn",
            VoiceSettingsMessage.StandInMissing);
        yield return InProfile("leah", leah => leah with { StandIn = "nobody" }, "StandIn",
            VoiceSettingsMessage.StandInUnknown);
        yield return InProfile("leah", leah => leah with { StandIn = "tone" }, "StandIn",
            VoiceSettingsMessage.StandInNotPiper);
        yield return InProfile("leah", leah => leah with { StandIn = "piper4" }, "StandIn",
            VoiceSettingsMessage.StandInOfAnotherLanguage);
        yield return InProfile("cori", cori => cori with { StandIn = "cori" }, "StandIn",
            VoiceSettingsMessage.StandInNotWanted);
        yield return InProfile("tone", tone => tone with { StandIn = "cori" }, "StandIn",
            VoiceSettingsMessage.StandInNotWanted);

        yield return InProfile("cori", cori => cori with { Speaker = "x" }, "Speaker",
            VoiceSettingsMessage.SpeakerNotANumber);
        yield return InProfile("leah", leah => leah with { Speaker = "0" }, "Speaker",
            VoiceSettingsMessage.SpeakerNotWanted);

        yield return Mistake(InRegion(""), "Voice:Azure:Region", VoiceSettingsMessage.RegionNotPlain, "blank");
        yield return Mistake(InRegion("south africa"), "Voice:Azure:Region", VoiceSettingsMessage.RegionNotPlain,
            "a space");
        yield return Mistake(InRegion("a.b"), "Voice:Azure:Region", VoiceSettingsMessage.RegionNotPlain, "a dot");
        yield return Mistake(InRegion("é"), "Voice:Azure:Region", VoiceSettingsMessage.RegionNotPlain,
            "a letter past z");
        yield return Mistake(InRegion("abcdefghijklmnopqrstuvwxy"), "Voice:Azure:Region",
            VoiceSettingsMessage.RegionNotPlain, "25 letters");

        yield return Mistake(WithKey("a-made-up-kéy"), "Voice:Azure:SpeechKey", VoiceSettingsMessage.KeyNotPlain,
            "a letter past z");
        yield return Mistake(WithKey("“a-made-up-key”"), "Voice:Azure:SpeechKey", VoiceSettingsMessage.KeyNotPlain,
            "curly quotes");
        yield return Mistake(WithKey("a-made-up-key "), "Voice:Azure:SpeechKey", VoiceSettingsMessage.KeyNotPlain,
            "a space at the end");
        yield return Mistake(WithKey("a-made-up\nkey"), "Voice:Azure:SpeechKey", VoiceSettingsMessage.KeyNotPlain,
            "a line break");

        yield return Mistake(GoodList() with { Piper = new PiperVoiceOptions { Program = "python" } },
            "Voice:Piper:Program", VoiceSettingsMessage.PathNotFull);
        yield return Mistake(GoodList() with { Piper = new PiperVoiceOptions { VoicesFolder = "voices" } },
            "Voice:Piper:VoicesFolder", VoiceSettingsMessage.PathNotFull);

        // Each of these is a full path to Windows, and leads to another computer.
        string[] elsewhere =
            ["//another-pc/share/voices", @"\\another-pc\share", @"/\another-pc\share", @"\??\UNC\another-pc\share"];
        foreach (var path in elsewhere)
        {
            yield return Mistake(GoodList() with { Piper = new PiperVoiceOptions { Program = path } },
                "Voice:Piper:Program", VoiceSettingsMessage.PathNotFull, path);
            yield return Mistake(GoodList() with { Piper = new PiperVoiceOptions { VoicesFolder = path } },
                "Voice:Piper:VoicesFolder", VoiceSettingsMessage.PathNotFull, path);
        }

        // One mistake that could show in more than one place is still said once, where it is.
        yield return InProfile("cori", cori => cori with { Provider = "pipe" }, "Provider",
            VoiceSettingsMessage.ProviderUnknown, "a stand-in's own");
        yield return InProfile("cori", cori => cori with { Language = "" }, "Language",
            VoiceSettingsMessage.LanguageUnknown, "a stand-in's own");
        yield return InProfile("leah", WithNothingRight, "Provider", VoiceSettingsMessage.ProviderUnknown,
            "with a wrong stand-in and speaker");
        yield return Mistake(WithAStandInWrongTwice(), "Voice:Profiles:leah:StandIn",
            VoiceSettingsMessage.StandInNotPiper, "of another language too");
    }

    /// <summary>Each text setting given as a null, with what is refused for it.</summary>
    private static IEnumerable<TestCaseData> Nulls()
    {
        yield return Null("Voice:Afrikaans", GoodList() with { Afrikaans = null! },
            VoiceSettingsMessage.ChoiceNotAVoice);
        yield return Null("Voice:English", GoodList() with { English = null! }, VoiceSettingsMessage.ChoiceNotAVoice);
        yield return Null("Voice:Profiles:leah:Provider", WithProfile("leah", leah => leah with { Provider = null! }),
            VoiceSettingsMessage.ProviderUnknown);
        yield return Null("Voice:Profiles:leah:Voice", WithProfile("leah", leah => leah with { Voice = null! }),
            VoiceSettingsMessage.VoiceNotPlain);
        yield return Null("Voice:Profiles:leah:Language", WithProfile("leah", leah => leah with { Language = null! }),
            VoiceSettingsMessage.LanguageUnknown);
        yield return Null("Voice:Azure:Region", InRegion(null!), VoiceSettingsMessage.RegionNotPlain);
        yield return Null("Voice:Azure:SpeechKey",
            GoodList() with { Azure = new AzureVoiceOptions { SpeechKey = null! } }, why: null);
        yield return Null("Voice:Piper:Program", GoodList() with { Piper = new PiperVoiceOptions { Program = null! } },
            why: null);
        yield return Null("Voice:Piper:VoicesFolder",
            GoodList() with { Piper = new PiperVoiceOptions { VoicesFolder = null! } }, why: null);
    }

    /// <summary>A key pasted into each setting, with something refused each time.</summary>
    private static IEnumerable<TestCaseData> PastedKeys()
    {
        yield return Pasted("Afrikaans", GoodList() with { Afrikaans = MadeUpKey });
        yield return Pasted("Provider", WithProfile("leah", leah => leah with { Provider = MadeUpKey }));
        yield return Pasted("Language", WithProfile("leah", leah => leah with { Language = MadeUpKey }));
        yield return Pasted("Voice", WithProfile("leah", leah => leah with { Voice = MadeUpKey }));
        yield return Pasted("StandIn", WithProfile("leah", leah => leah with { StandIn = MadeUpKey }));
        yield return Pasted("Speaker", WithProfile("cori", cori => cori with { Speaker = MadeUpKey }));
        yield return Pasted("Region", InRegion(MadeUpKey));
        yield return Pasted("Program", GoodList() with { Piper = new PiperVoiceOptions { Program = MadeUpKey } });
        yield return Pasted("VoicesFolder",
            GoodList() with { Piper = new PiperVoiceOptions { VoicesFolder = MadeUpKey } });

        // In its own place the key is right, so another setting is what's refused.
        yield return Pasted("SpeechKey", GoodList() with
        {
            English = "",
            Azure = new AzureVoiceOptions { SpeechKey = MadeUpKey }
        });
    }

    /// <summary>A case named for its setting and its reason, and for what sets it apart where they repeat.</summary>
    private static TestCaseData Mistake(VoiceOptions options, string setting, VoiceSettingsMessage why,
        string? which = null)
    {
        string[] names = which is null ? [setting, why.ToString()] : [setting, why.ToString(), which];
        return new TestCaseData(options, setting, why).SetArgDisplayNames(names);
    }

    /// <summary>A case with one voice on the list changed.</summary>
    private static TestCaseData InProfile(string name, Func<VoiceProfileOptions, VoiceProfileOptions> change,
        string setting, VoiceSettingsMessage why, string? which = null) =>
        Mistake(WithProfile(name, change), $"Voice:Profiles:{name}:{setting}", why, which);

    /// <summary>A case with a null in this setting, refused for this reason or not at all.</summary>
    private static TestCaseData Null(string setting, VoiceOptions options, VoiceSettingsMessage? why)
    {
        string[] refusals = why is null ? [] : [Refusal(setting, why.Value)];
        return new TestCaseData(options, refusals).SetArgDisplayNames(setting);
    }

    /// <summary>A case with a key in this setting.</summary>
    private static TestCaseData Pasted(string setting, VoiceOptions options) =>
        new TestCaseData(options).SetArgDisplayNames(setting);

    /// <summary>Every refusal of these settings, with each Piper voice's file saying this, or no file there.</summary>
    private static IReadOnlyList<string> FindRefusals(VoiceOptions options, InstalledVoice? installed = null)
    {
        var validator = new VoiceOptionsValidator((_, _) => installed);
        return [.. validator.Validate(Options.DefaultName, options).Failures ?? []];
    }

    /// <summary>The words that refuse this setting for this reason.</summary>
    private static string Refusal(string setting, VoiceSettingsMessage why)
    {
        var refused = new RefusedHoles(setting, Words(why));
        return MessageText.Format(VoiceSettingsMessage.Refused, refused);
    }

    /// <summary>A reason's own words. The two that name every choice are written out, as a person reads them.</summary>
    private static string Words(VoiceSettingsMessage why) => why switch
    {
        VoiceSettingsMessage.ProviderUnknown => "Write who makes this voice, one of: azure, piper, pretend.",
        VoiceSettingsMessage.LanguageUnknown => "Write the language this voice speaks, one of: afrikaans, english.",
        _ => MessageText.Template(why)
    };

    /// <summary>The good list with this region.</summary>
    private static VoiceOptions InRegion(string region) =>
        GoodList() with { Azure = new AzureVoiceOptions { Region = region } };

    /// <summary>The good list with this key.</summary>
    private static VoiceOptions WithKey(string key) =>
        GoodList() with { Azure = new AzureVoiceOptions { SpeechKey = key } };

    /// <summary>The good list with one voice on it changed.</summary>
    private static VoiceOptions WithProfile(string name, Func<VoiceProfileOptions, VoiceProfileOptions> change)
    {
        var options = GoodList();
        options.Profiles[name] = change(options.Profiles[name]);
        return options;
    }

    /// <summary>A voice whose provider can't be read, with a stand-in and a speaker that no voice could have.</summary>
    private static VoiceProfileOptions WithNothingRight(VoiceProfileOptions voice) => voice with
    {
        Provider = "azur",
        StandIn = "nobody",
        Speaker = "x"
    };

    /// <summary>The good list, with a pretend Afrikaans voice on it that stands in for the English one.</summary>
    private static VoiceOptions WithAStandInWrongTwice()
    {
        var options = WithProfile("leah", leah => leah with { StandIn = "klank" });
        options.Profiles["klank"] = new VoiceProfileOptions
        {
            Provider = "pretend",
            Language = "afrikaans"
        };
        return options;
    }

    /// <summary>Five voices with nothing wrong, two of them chosen, and Piper in a folder with a full path.</summary>
    private static VoiceOptions GoodList() => new()
    {
        Afrikaans = "willem",
        English = "leah",
        Piper = new PiperVoiceOptions
        {
            Program = Path.Combine(Path.GetTempPath(), "python"),
            VoicesFolder = Path.GetTempPath()
        },
        Profiles = new Dictionary<string, VoiceProfileOptions>
        {
            ["willem"] = new()
            {
                Provider = "azure",
                Voice = "af-ZA-WillemNeural",
                Language = "afrikaans",
                StandIn = "piper4"
            },
            ["piper4"] = new()
            {
                Provider = "piper",
                Voice = "af_ZA-google-medium",
                Language = "afrikaans",
                Speaker = "3"
            },
            ["leah"] = new()
            {
                Provider = "azure",
                Voice = "en-ZA-LeahNeural",
                Language = "english",
                StandIn = "cori"
            },
            ["cori"] = new()
            {
                Provider = "piper",
                Voice = "en_GB-cori-medium",
                Language = "english"
            },
            ["tone"] = new()
            {
                Provider = "pretend",
                Language = "english"
            }
        }
    };
}
