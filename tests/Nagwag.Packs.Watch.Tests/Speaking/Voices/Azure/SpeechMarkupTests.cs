using System.Xml.Linq;
using Nagwag.Packs.Watch.Speaking;
using Nagwag.Packs.Watch.Speaking.Voices;
using Nagwag.Packs.Watch.Speaking.Voices.Azure;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles;

namespace Nagwag.Packs.Watch.Tests.Speaking.Voices.Azure;

/// <summary>What Azure is asked to say: the right voice, in the right language, and exactly the words.</summary>
public class SpeechMarkupTests
{
    private static readonly XNamespace Speech = "http://www.w3.org/2001/10/synthesis";
    private static readonly XName Language = XNamespace.Xml + "lang";

    /// <summary>The markup is only this, written out whole, with nothing in front of it.</summary>
    [Test]
    public void TheMarkup_IsWrittenOutWhole()
    {
        const string expected = """<speak version="1.0" xmlns="http://www.w3.org/2001/10/synthesis" xml:lang="af-ZA"><voice name="en-US-AvaMultilingualNeural"><lang xml:lang="af-ZA">Môre, Jan &amp; Piet</lang></voice></speak>""";
        var ava = Profile("en-US-AvaMultilingualNeural", SpokenLanguage.Afrikaans);

        Assert.That(SpeechMarkup.For(ava, "Môre, Jan & Piet"), Is.EqualTo(expected));
    }

    /// <summary>
    /// A voice speaks the language and country its name starts with, or all there is when its name has no such parts.
    /// One that speaks many is told South Africa's, and only for that one are the words marked with it.
    /// </summary>
    [TestCase("af-ZA-WillemNeural", SpokenLanguage.Afrikaans, "af-ZA", null)]
    [TestCase("en-ZA-LeahNeural", SpokenLanguage.English, "en-ZA", null)]
    [TestCase("en-GB-SoniaNeural", SpokenLanguage.English, "en-GB", null)]
    [TestCase("en_GB", SpokenLanguage.English, "en_GB", null)]
    [TestCase("en-US-AvaMultilingualNeural", SpokenLanguage.Afrikaans, "af-ZA", "af-ZA")]
    [TestCase("en-US-AvaMultilingualNeural", SpokenLanguage.English, "en-ZA", "en-ZA")]
    public void AVoice_IsToldItsLanguage(string voice, SpokenLanguage language, string whole, string? words)
    {
        var speak = Read(SpeechMarkup.For(Profile(voice, language), "a marked sentence"));

        var said = speak?.Element(Speech + "voice");
        Assert.Multiple(() =>
        {
            Assert.That(said?.Attribute("name")?.Value, Is.EqualTo(voice));
            Assert.That(speak?.Attribute(Language)?.Value, Is.EqualTo(whole));
            Assert.That(said?.Element(Speech + "lang")?.Attribute(Language)?.Value, Is.EqualTo(words));
            Assert.That(said?.Value, Is.EqualTo("a marked sentence"));
        });
    }

    /// <summary>The words arrive as they were written, also those that look like markup.</summary>
    [TestCase("Môre, reën")]
    [TestCase("083 555 0142")]
    [TestCase("Jan & Piet")]
    [TestCase("a </voice> b")]
    public void TheWords_ArriveAsTheyWereWritten(string words)
    {
        var speak = Read(SpeechMarkup.For(Profile("en-ZA-LeahNeural", SpokenLanguage.English), words));

        Assert.That(speak?.Element(Speech + "voice")?.Value, Is.EqualTo(words));
    }

    /// <summary>The markup as Azure would read it. Markup that can't be read fails the test that asked.</summary>
    private static XElement? Read(string markup)
    {
        XElement? speak = null;
        Assert.That(() => speak = XElement.Parse(markup, LoadOptions.PreserveWhitespace), Throws.Nothing);
        return speak;
    }

    /// <summary>An Azure voice of this name, with no stand-in.</summary>
    private static VoiceProfile Profile(string voice, SpokenLanguage language) =>
        new("chosen", VoiceProviderName.Azure, voice, language, Speaker: null, StandIn: null);
}
