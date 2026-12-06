using Nagwag.Devices.Service.Frames;

namespace Nagwag.Devices.Service.Tests.Frames;

/// <summary>
/// A picture's id is 128 random bits, written as 22 URL-safe characters, and each id has exactly one text.
/// </summary>
public class FrameIdTests
{
    private const string UrlSafe = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_";

    /// <summary>A thousand new ids are a thousand different ids.</summary>
    [Test]
    public void NewIds_AreNeverTheSame()
    {
        var ids = Enumerable.Range(0, 1000).Select(_ => FrameId.New()).ToList();

        Assert.That(ids.Distinct().Count(), Is.EqualTo(1000));
    }

    /// <summary>An id's text is 22 characters, every one from the URL-safe set.</summary>
    [Test]
    public void AnIdsText_Is22UrlSafeCharacters()
    {
        var text = FrameId.New().ToString();

        Assert.That(text, Has.Length.EqualTo(22));
        Assert.That(text.All(UrlSafe.Contains), Is.True, text);
    }

    /// <summary>An id's own text reads back as the same id.</summary>
    [Test]
    public void AnIdsOwnText_ParsesBackToTheSameId()
    {
        var id = FrameId.New();

        Assert.That(FrameId.TryParse(id.ToString(), out var parsed), Is.True);
        Assert.That(parsed, Is.EqualTo(id));
    }

    /// <summary>
    /// A text that is the wrong length, holds a character outside the URL-safe set, or isn't the one text its bits
    /// are written as, is no id.
    /// </summary>
    [TestCase("", TestName = "Empty")]
    [TestCase("                      ", TestName = "Whitespace")]
    [TestCase("AAAAAAAAAAAAAAAAAAAAA", TestName = "Twenty-one characters")]
    [TestCase("AAAAAAAAAAAAAAAAAAAAAAA", TestName = "Twenty-three characters")]
    [TestCase("AAAAAAAAAAAAAAAAAAAA+Q", TestName = "A plus")]
    [TestCase("AAAAAAAAAAAAAAAAAAAA/Q", TestName = "A slash")]
    [TestCase("AAAAAAAAAAAAAAAAAAAAA=", TestName = "An equals sign")]
    [TestCase("AAAAAAAAAA AAAAAAAAAAQ", TestName = "A space")]
    [TestCase("AAAAAAAAAAAAAAAAAAA%41", TestName = "A percent sign")]
    [TestCase("AAAAAAAAAAAAAAAAAAAAAB", TestName = "The last character's unused bits set")]
    public void ATextThatIsNotAnIdsOneText_IsRefused(string text) =>
        Assert.That(FrameId.TryParse(text, out _), Is.False);

    /// <summary>Beside the refusals: texts of the same shape, in their one canonical form, are ids.</summary>
    [TestCase("AAAAAAAAAAAAAAAAAAAAAA")]
    [TestCase("AAAAAAAAAAAAAAAAAAAA-Q")]
    [TestCase("AAAAAAAAAAAAAAAAAAAA_Q")]
    [TestCase("AAAAAAAAAAAAAAAAAAAAAQ")]
    public void ACanonicalText_IsAnId(string text)
    {
        Assert.That(FrameId.TryParse(text, out var id), Is.True);
        Assert.That(id.ToString(), Is.EqualTo(text));
    }
}
