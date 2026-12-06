using Nagwag.Devices.Service.Frames;

namespace Nagwag.Devices.Service.Tests.Frames;

/// <summary>
/// A picture's address is written one way only, and read back only when it is exactly that text, so a wrong address
/// can never lead to another picture.
/// </summary>
public class FrameAddressTests
{
    private const string UrlSafe = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_";

    private readonly FrameAddress _gateCamera = new("gate-camera");

    /// <summary>The address names the camera, the device and the capture, and reads back as the same capture.</summary>
    [Test]
    public void AnAddress_IsWrittenOneWay_AndReadsBackAsTheSameCapture()
    {
        var id = FrameId.New();

        var address = _gateCamera.Write(id);

        Assert.That(address, Is.EqualTo($"nagwag://camera/gate-camera/frames/{id}"));
        Assert.That(_gateCamera.TryRead(address, out var read), Is.True);
        Assert.That(read, Is.EqualTo(id));
    }

    /// <summary>
    /// An address with one thing wrong is refused, whatever the thing: each case is built from a real capture id.
    /// </summary>
    [TestCase("https://camera/gate-camera/frames/{id}", TestName = "Another scheme")]
    [TestCase("NAGWAG://camera/gate-camera/frames/{id}", TestName = "The scheme in capitals")]
    [TestCase("nagwag://Camera/gate-camera/frames/{id}", TestName = "The camera in capitals")]
    [TestCase("nagwag://me@camera/gate-camera/frames/{id}", TestName = "User information")]
    [TestCase("nagwag://camera:80/gate-camera/frames/{id}", TestName = "A port")]
    [TestCase("nagwag://camera/gate-camera/frames/{id}?x=1", TestName = "A query")]
    [TestCase("nagwag://camera/gate-camera/frames/{id}#x", TestName = "A fragment")]
    [TestCase("nagwag://camera/gate-camera/{id}", TestName = "A missing segment")]
    [TestCase("nagwag://camera/gate-camera/frames/{id}/x", TestName = "An extra segment")]
    [TestCase("nagwag://camera/gate-camera/frames/{id}/", TestName = "A trailing slash")]
    [TestCase("nagwag://camera/door-camera/frames/{id}", TestName = "Another device's id")]
    [TestCase("nagwag://camera/gate%2Dcamera/frames/{id}", TestName = "A percent-encoded character")]
    [TestCase("nagwag://camera/gate-camera/frames/{id21}", TestName = "A capture id of 21 characters")]
    [TestCase("nagwag://camera/gate-camera/frames/{id23}", TestName = "A capture id of 23 characters")]
    [TestCase("nagwag://camera/gate-camera/frames/{idOutside}", TestName = "A character outside the URL-safe set")]
    [TestCase("nagwag://camera/gate-camera/frames/{idNotCanonical}", TestName = "A capture id not in its one form")]
    public void AnAddressWithOneThingWrong_IsRefused(string template)
    {
        var address = Filled(template, FrameId.New());

        Assert.That(_gateCamera.TryRead(address, out _), Is.False, address);
    }

    /// <summary>The address template with a real capture id put in, whole or with one thing wrong with it.</summary>
    private static string Filled(string template, FrameId id)
    {
        var text = id.ToString();

        // An id's last character uses only its top two bits, so the next character of the alphabet sets an unused one.
        var notCanonical = $"{text[..^1]}{UrlSafe[UrlSafe.IndexOf(text[^1]) + 1]}";

        return template
            .Replace("{id21}", text[..^1])
            .Replace("{id23}", $"{text}A")
            .Replace("{idOutside}", $"{text[..^1]}+")
            .Replace("{idNotCanonical}", notCanonical)
            .Replace("{id}", text);
    }
}
