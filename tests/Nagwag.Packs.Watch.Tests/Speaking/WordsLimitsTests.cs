using Nagwag.Packs.Watch.Speaking;
using Nagwag.Packs.Watch.Speaking.Voices;
using Nagwag.Packs.Watch.Speaking.Voices.Azure;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles;

namespace Nagwag.Packs.Watch.Tests.Speaking;

/// <summary>
/// Which words may be said: 160 characters of plain text on one line, and nothing a voice can't be given.
/// </summary>
public class WordsLimitsTests
{
    /// <summary>
    /// How many of the 65,536 there are may be said: all but 65 control characters, 2,048 halves of a pair, the two
    /// that are never a character, and the two that start and end markup.
    /// </summary>
    private const int MayBeSaid = 63_419;

    /// <summary>What is said of a character that can't be said.</summary>
    private static readonly string CantBeSaid = """
        Nothing was said: the words hold a character that can't be said, such as a new line or a tab, and only one
        plain line is said.
        """.ReplaceLineEndings(" ");

    private static readonly VoiceProfile Leah = new("leah", VoiceProviderName.Azure, "en-ZA-LeahNeural",
        SpokenLanguage.English, Speaker: null, StandIn: null);

    /// <summary>With 161 characters nothing is said, and the answer has both numbers.</summary>
    [Test]
    public void OneCharacterTooMany_IsRefused_WithBothNumbers() =>
        Assert.That(Refusal(new string('a', 161)), Is.EqualTo(TooMany(161)));

    /// <summary>
    /// 160 characters may be said. One is what a person sees as one, such as an accented letter written as two, or a
    /// smile.
    /// </summary>
    [TestCase("a")]
    [TestCase("e\u0301")]
    [TestCase("\U0001F642")]
    public void AHundredAndSixty_MayBeSaid(string character)
    {
        var words = string.Concat(Enumerable.Repeat(character, 160));

        Assert.That(Refusal(words), Is.Null);
    }

    /// <summary>
    /// One letter can carry any number of accents. A person sees one character, but it is counted as the 321 it is.
    /// </summary>
    [Test]
    public void OneLetterWithHundredsOfAccents_IsRefused()
    {
        var accents = new string('\u0301', 320);

        Assert.That(Refusal($"a{accents}"), Is.EqualTo(TooMany(321)));
    }

    /// <summary>No words, markup and what a voice takes for sound codes are refused, each for its own reason.</summary>
    [TestCase(null, "Nothing was said: there were no words to say.")]
    [TestCase("", "Nothing was said: there were no words to say.")]
    [TestCase("   ", "Nothing was said: there were no words to say.")]
    [TestCase("2 < 3",
        "Nothing was said: the words hold < or >, and only plain words are said, never markup.")]
    [TestCase("3 > 2",
        "Nothing was said: the words hold < or >, and only plain words are said, never markup.")]
    [TestCase("[[h@l'oU]]",
        "Nothing was said: the words hold [[, which a voice can take for sound codes.")]
    public void WordsThatArentPlain_AreRefused(string? words, string why) =>
        Assert.That(Refusal(words), Is.EqualTo(why));

    /// <summary>
    /// A new line is refused wherever it stands, and so are either half of a pair on its own and one that is never a
    /// character.
    /// </summary>
    [TestCase(0x000A)]
    [TestCase(0xD83D)]
    [TestCase(0xDE42)]
    [TestCase(0xFFFE)]
    public void ACharacterThatCantBeSaid_IsRefused_WhereverItStands(int code)
    {
        // Given as a number, since half a pair in a test's own arguments would be changed on its way here.
        var character = (char)code;

        Assert.Multiple(() =>
        {
            Assert.That(Refusal($"{character}ab"), Is.EqualTo(CantBeSaid), "in front");
            Assert.That(Refusal($"a{character}b"), Is.EqualTo(CantBeSaid), "in the middle");
            Assert.That(Refusal($"ab{character}"), Is.EqualTo(CantBeSaid), "at the end");
        });
    }

    /// <summary>
    /// What people do write may be said: accents, numbers, an ampersand, a dash, one bracket and a smile.
    /// </summary>
    [TestCase("Môre, reën")]
    [TestCase("083 555 0142")]
    [TestCase("Jan & Piet")]
    [TestCase("-5 degrees")]
    [TestCase("[one] two")]
    [TestCase("hi \U0001F642")]
    public void PlainWords_MayBeSaid(string words) => Assert.That(Refusal(words), Is.Null);

    /// <summary>
    /// Whatever character may be said between two letters, Azure's markup can hold. So the two rules can't drift apart.
    /// </summary>
    [Test]
    public void EveryCharacterThatMayBeSaid_FitsInAzuresMarkup()
    {
        var maySay = Enumerable.Range(char.MinValue, char.MaxValue + 1)
            .Where(code => Refusal(Between(code)) is null)
            .ToList();

        var cantBeWritten = maySay.Where(code => !CanBeWritten(Between(code))).Select(code => $"U+{code:X4}");
        Assert.Multiple(() =>
        {
            Assert.That(cantBeWritten, Is.Empty);
            Assert.That(maySay, Has.Count.EqualTo(MayBeSaid));
        });
    }

    /// <summary>This character between two letters.</summary>
    private static string Between(int code) => $"a{(char)code}b";

    /// <summary>What is said of this many characters, on one line.</summary>
    private static string TooMany(int characters) => $"""
        Nothing was said: this is {characters} characters, and at most 160 are said at once. Shorten it only when the
        person asks.
        """.ReplaceLineEndings(" ");

    /// <summary>Why these words may not be said, on one line, or none when they may.</summary>
    private static string? Refusal(string? words) =>
        WordsLimits.Default.TryAccept(words, out var refusal) ? null : refusal.ReplaceLineEndings(" ");

    /// <summary>Whether Azure's markup takes these words. Which error says it doesn't is .NET's own affair.</summary>
    private static bool CanBeWritten(string words)
    {
        try
        {
            SpeechMarkup.For(Leah, words);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
