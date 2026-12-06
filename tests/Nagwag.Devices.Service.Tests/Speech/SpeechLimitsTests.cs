using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Speech;
using Nagwag.Devices.Service.Messages.Speech.Holes;
using Nagwag.Devices.Service.Speech;

namespace Nagwag.Devices.Service.Tests.Speech;

/// <summary>
/// What the speaker will say: at most 200 characters as a person counts them, not blank, and plain words only on
/// one line. Each refusal names its own reason, and a text that passes answers none.
/// </summary>
public class SpeechLimitsTests
{
    /// <summary>A smiling face, one character to a person, two UTF-16 units to a string.</summary>
    private const string Emoji = "\U0001F600";

    /// <summary>An e with a combining acute accent, one character to a person, two units to a string.</summary>
    private const string AccentedE = "é";

    private static readonly SpeechLimits Limits = SpeechLimits.Default;

    /// <summary>The limits the device keeps: 200 characters, 15 seconds, a 5-second rest and a volume of 70.</summary>
    [Test]
    public void TheDefaultLimits_AreTheDevicesOwn()
    {
        Assert.That(Limits.MaxCharacters, Is.EqualTo(200));
        Assert.That(Limits.Deadline, Is.EqualTo(TimeSpan.FromSeconds(15)));
        Assert.That(Limits.Cooldown, Is.EqualTo(TimeSpan.FromSeconds(5)));
        Assert.That(Limits.VolumePercent, Is.EqualTo(70));
    }

    /// <summary>
    /// Two hundred characters pass, counted as a person counts them, even where the string holds twice as many
    /// units; and a text that passes answers no refusal.
    /// </summary>
    [TestCase("a")]
    [TestCase(Emoji)]
    [TestCase(AccentedE)]
    public void TwoHundredCharacters_Pass_CountedAsAPersonCountsThem(string character)
    {
        var text = Repeat(character, 200);

        var accepted = Limits.TryAccept(text, out var refusal);

        Assert.That(accepted, Is.True);
        Assert.That(refusal, Is.Null);
    }

    /// <summary>Two hundred and one are refused, saying how many there were and the most the speaker says.</summary>
    [TestCase("a")]
    [TestCase(Emoji)]
    [TestCase(AccentedE)]
    public void TwoHundredAndOneCharacters_AreRefused_SayingHowManyAndTheMost(string character)
    {
        var text = Repeat(character, 201);
        var tooLong = new TooLongHoles(201, 200);

        var accepted = Limits.TryAccept(text, out var refusal);

        Assert.That(accepted, Is.False);
        Assert.That(refusal, Is.EqualTo(MessageText.Format(SpeechToolMessage.TooLong, tooLong)));
    }

    /// <summary>An empty text, or one of spaces only, is refused: there is nothing to say.</summary>
    [TestCase("")]
    [TestCase("   ")]
    public void ABlankText_IsRefused_SayingThereIsNothingToSay(string text)
    {
        var accepted = Limits.TryAccept(text, out var refusal);

        Assert.That(accepted, Is.False);
        Assert.That(refusal, Is.EqualTo(MessageText.Template(SpeechToolMessage.Blank)));
    }

    /// <summary>A text with an angle bracket, SSML among them, is refused: only plain words are spoken.</summary>
    [TestCase("<speak>Hello</speak>")]
    [TestCase("Stay back < 5 metres")]
    [TestCase("Gate > open")]
    public void ATextWithAnAngleBracket_IsRefused_SayingOnlyPlainWordsAreSpoken(string text)
    {
        var accepted = Limits.TryAccept(text, out var refusal);

        Assert.That(accepted, Is.False);
        Assert.That(refusal, Is.EqualTo(MessageText.Template(SpeechToolMessage.NotPlain)));
    }

    /// <summary>A text with a control character, a new line and a tab among them, is refused, saying so.</summary>
    [TestCase("Hello\nthere")]
    [TestCase("Hello\tthere")]
    [TestCase("Hello\u0007there")]
    public void ATextWithAControlCharacter_IsRefused_SayingSo(string text)
    {
        var accepted = Limits.TryAccept(text, out var refusal);

        Assert.That(accepted, Is.False);
        Assert.That(refusal, Is.EqualTo(MessageText.Template(SpeechToolMessage.ControlCharacter)));
    }

    /// <summary>
    /// A plain sentence passes, an emoji joined from several people by zero-width joiners too, since a joiner isn't
    /// a control character.
    /// </summary>
    [TestCase("Hello, this is Nagwag. You are on camera.")]
    [TestCase("A family \U0001F468‍\U0001F469‍\U0001F467 is at the gate.")]
    public void APlainSentence_Passes(string text)
    {
        var accepted = Limits.TryAccept(text, out var refusal);

        Assert.That(accepted, Is.True);
        Assert.That(refusal, Is.Null);
    }

    /// <summary>Each refusal is its own text, so a caller can tell why it was refused.</summary>
    [Test]
    public void EachRefusal_IsItsOwnText()
    {
        string[] texts = [Repeat("a", 201), " ", "<speak>Hi</speak>", "Hi\nthere"];

        var refusals = texts.Select(text => Limits.TryAccept(text, out var refusal) ? null : refusal).ToList();

        Assert.That(refusals, Has.None.Null);
        Assert.That(refusals, Is.Unique);
    }

    /// <summary>A text of one character, repeated.</summary>
    private static string Repeat(string character, int count) => string.Concat(Enumerable.Repeat(character, count));
}
