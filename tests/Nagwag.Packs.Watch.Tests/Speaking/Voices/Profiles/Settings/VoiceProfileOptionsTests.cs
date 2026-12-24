using Nagwag.Packs.Watch.Speaking.Voices.Profiles.Settings;

namespace Nagwag.Packs.Watch.Tests.Speaking.Voices.Profiles.Settings;

/// <summary>A speaker's number is read from the settings' text, and a wrong one is told apart from none.</summary>
public class VoiceProfileOptionsTests
{
    /// <summary>A whole number from 0 up is the speaker.</summary>
    [TestCase("3", 3)]
    [TestCase("0", 0)]
    public void AWholeNumber_IsTheSpeaker(string set, int expected)
    {
        var isRead = With(set).TryReadSpeaker(out var speaker);

        Assert.Multiple(() =>
        {
            Assert.That(isRead, Is.True);
            Assert.That(speaker, Is.EqualTo(expected));
        });
    }

    /// <summary>A speaker that isn't set is no speaker, and no mistake.</summary>
    [TestCase(null)]
    [TestCase("")]
    public void NothingSet_IsNoSpeaker(string? set)
    {
        var isRead = With(set).TryReadSpeaker(out var speaker);

        Assert.Multiple(() =>
        {
            Assert.That(isRead, Is.True);
            Assert.That(speaker, Is.Null);
        });
    }

    /// <summary>Anything but digits is refused, and so is a number too big to hold.</summary>
    [TestCase("x")]
    [TestCase("-1")]
    [TestCase("3.5")]
    [TestCase("+3")]
    [TestCase("99999999999")]
    public void AnythingElse_IsRefused(string set)
    {
        var isRead = With(set).TryReadSpeaker(out var speaker);

        Assert.Multiple(() =>
        {
            Assert.That(isRead, Is.False);
            Assert.That(speaker, Is.Null);
        });
    }

    /// <summary>A voice on the list with this speaker set.</summary>
    private static VoiceProfileOptions With(string? speaker) => new() { Speaker = speaker };
}
