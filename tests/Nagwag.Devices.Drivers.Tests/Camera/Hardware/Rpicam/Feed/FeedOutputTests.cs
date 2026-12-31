using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Feed;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Feed;

/// <summary>
/// What the open camera's program writes is cut into its pictures exactly, wherever the pipe chops it up. Anything that
/// isn't a picture and its text ends the feed instead of being skipped, and nothing grows without end.
/// </summary>
public sealed class FeedOutputTests
{
    /// <summary>The most a picture may weigh here.</summary>
    private const int Cap = 10_000;

    private static readonly byte[] Text = WrittenByTheCamera.Text(1);

    /// <summary>
    /// Two pictures come out byte for byte with their own text, though they were cut in two at any place there is.
    /// </summary>
    [Test]
    public void TwoPictures_CutAnywhere_ComeOutWhole()
    {
        byte[] first = WrittenByTheCamera.Jpeg(plainBytes: 3);
        byte[] second = WrittenByTheCamera.Jpeg(plainBytes: 5);
        byte[] secondText = WrittenByTheCamera.Text(2);
        byte[] written = [.. first, .. Text, .. second, .. secondText];

        Assert.Multiple(() =>
        {
            for (int cut = 0; cut <= written.Length; cut++)
            {
                var pictures = Split(written[..cut], written[cut..]);
                Assert.That(pictures.Select(picture => picture.Jpeg), Is.EqualTo(new[] { first, second }), $"{cut}");
                Assert.That(pictures.Select(picture => picture.Text), Is.EqualTo(new[] { Text, secondText }), $"{cut}");
            }
        });
    }

    /// <summary>The same two pictures come out whole when every byte comes alone.</summary>
    [Test]
    public void TwoPictures_AByteAtATime_ComeOutWhole()
    {
        byte[] jpeg = WrittenByTheCamera.Jpeg(plainBytes: 3);
        byte[] written = [.. jpeg, .. Text, .. jpeg, .. Text];

        var pictures = Split([.. written.Select(one => new[] { one })]);

        Assert.That(pictures.Select(picture => picture.Jpeg), Is.EqualTo(new[] { jpeg, jpeg }));
    }

    /// <summary>A picture cut off anywhere before its text's empty line is no picture yet.</summary>
    [Test]
    public void ATornPicture_IsNeverGiven()
    {
        byte[] written = [.. WrittenByTheCamera.Jpeg(plainBytes: 3), .. Text];

        Assert.Multiple(() =>
        {
            for (int length = 0; length < written.Length; length++)
                Assert.That(Split(written[..length]), Is.Empty, $"{length}");
        });
    }

    /// <summary>Bytes that are no JPEG end the feed at once, and the next start is never looked for.</summary>
    [TestCaseSource(nameof(NoPictures))]
    public void BytesThatAreNoPicture_EndTheFeed(byte[] written) =>
        Assert.That(() => Split(written), Fails(CameraCause.JpegInvalid));

    /// <summary>
    /// A picture whose text is missing, so the next one starts right after it, or never ends, can't be told the time
    /// of.
    /// </summary>
    [Test]
    public void APictureWithoutTheEndOfItsText_HasNoTime()
    {
        byte[] jpeg = WrittenByTheCamera.Jpeg(plainBytes: 3);
        byte[] endless = [.. Enumerable.Repeat((byte)'a', FeedOutput.TextCapBytes + 1)];

        Assert.Multiple(() =>
        {
            Assert.That(() => Split([.. jpeg, .. jpeg]), Fails(CameraCause.TimeInvalid));
            Assert.That(() => Split([.. jpeg, .. endless]), Fails(CameraCause.TimeInvalid));
        });
    }

    /// <summary>
    /// A text that never ends in its empty line had said how warm the camera was, which goes with the failure.
    /// </summary>
    [Test]
    public void ATextWithoutItsEnd_StillSaysHowWarmTheCameraWas([Values] bool isEndless)
    {
        byte[] jpeg = WrittenByTheCamera.Jpeg(plainBytes: 3);
        byte[] after = isEndless ? [.. Enumerable.Repeat((byte)'a', FeedOutput.TextCapBytes)] : jpeg;
        byte[] unended = WrittenByTheCamera.Text(1, celsius: "60.000000")[..^1];

        Assert.That(() => Split([.. jpeg, .. unended, .. after]), Throws.TypeOf<CaptureFailedException>()
            .With.Property(nameof(CaptureFailedException.SensorCelsius)).EqualTo(60));
    }

    /// <summary>A picture exactly as heavy as the cap comes out, and one byte more ends the feed.</summary>
    [Test]
    public void APictureOverTheCap_EndsTheFeed_AndOneAtTheCapDoesNot()
    {
        int around = WrittenByTheCamera.Jpeg(plainBytes: 0).Length;

        Assert.Multiple(() =>
        {
            Assert.That(Split([.. WrittenByTheCamera.Jpeg(Cap - around), .. Text]), Has.Count.EqualTo(1));
            Assert.That(() => Split(WrittenByTheCamera.Jpeg(Cap - around + 1)), Fails(CameraCause.JpegOversized));
        });
    }

    /// <summary>What can't be the start or a part of a JPEG.</summary>
    private static IEnumerable<TestCaseData> NoPictures()
    {
        byte[] whole = [.. WrittenByTheCamera.Jpeg(plainBytes: 3), .. Text];
        yield return Named([0x00], "words before the first picture");
        yield return Named([0xFF, 0xD9], "an end with no start");
        yield return Named([.. whole, (byte)'\n', .. whole], "a stray byte between two pictures");
        yield return Named([0xFF, 0xD8, 0xFF, 0xD9], "a picture with nothing in it");
        yield return Named([0xFF, 0xD8, 0x12], "a part with no marker");
        yield return Named([0xFF, 0xD8, 0xFF, 0x00], "a picture's own byte before there are any");
        yield return Named([0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x01], "a part shorter than its own length");
        yield return Named([0xFF, 0xD8, 0xFF, 0xDA, 0x00, 0x02, 7, 0xFF, 0xD8], "a start inside a picture");
    }

    /// <summary>One case, by what is wrong with it.</summary>
    private static TestCaseData Named(byte[] written, string wrong) =>
        new TestCaseData(written).SetArgDisplayNames(wrong);

    /// <summary>The pictures that come out of these pieces, one after another.</summary>
    private static List<WrittenPicture> Split(params byte[][] pieces)
    {
        var output = new FeedOutput(Cap);
        var pictures = new List<WrittenPicture>();
        foreach (byte[] piece in pieces)
        {
            ReadOnlyMemory<byte> left = piece;
            while (output.TakeNext(ref left) is { } picture) pictures.Add(picture);
        }

        return pictures;
    }

    /// <summary>It fails as a capture for this cause.</summary>
    private static NUnit.Framework.Constraints.IResolveConstraint Fails(CameraCause cause) =>
        Throws.TypeOf<CaptureFailedException>().With.Property(nameof(CaptureFailedException.Cause)).EqualTo(cause);
}
