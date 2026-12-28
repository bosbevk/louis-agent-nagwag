using Nagwag.Devices.Service.Frames.Strip.Jpeg;

namespace Nagwag.Devices.Service.Tests.Frames.Strip.Jpeg;

/// <summary>Each limit of the walk: a picture at it is walked, and one past it is refused as unknown.</summary>
public sealed class PhotoBoundsTests
{
    [TestCase(16, 16)]
    [TestCase(4608, 2592)]
    public void ASizeAtTheLimit_IsWalked(int width, int height) => AssertWalked(TinyPhoto.Write(width, height));

    [TestCase(4624, 16)]
    [TestCase(16, 2608)]
    [TestCase(0, 16)]
    [TestCase(16, 0)]
    [TestCase(24, 16)]
    [TestCase(16, 8)]
    public void ASizeThatIsNot_IsRefused(int width, int height) => AssertRefused(TinyPhoto.Write(width, height));

    [Test]
    public void ASegmentShorterThanItsOwnLength_IsRefused() =>
        AssertRefused(TinyPhoto.Write(extra: [[0xFF, 0xFE, 0, 1]]));

    [Test]
    public void ASegmentThatRunsPastTheFile_IsRefused() =>
        AssertRefused(TinyPhoto.Write(extra: [[0xFF, 0xFE, 0xFF, 0xFF]]));

    [Test]
    public void SixtyFourSegments_AreRead_AndOneMoreIsRefused()
    {
        // The tiny photo has six of its own, the start of its data among them.
        var comment = TinyPhoto.Segment(0xFE, []);

        AssertWalked(TinyPhoto.Write(extra: [.. Enumerable.Repeat(comment, 58)]));
        AssertRefused(TinyPhoto.Write(extra: [.. Enumerable.Repeat(comment, 59)]));
    }

    [Test]
    public void ACodeTableOfMoreThan256Symbols_IsRefused()
    {
        AssertWalked(TinyPhoto.Write(extra: [Table(symbols: 256, (15, 1), (16, 255))]));
        AssertRefused(TinyPhoto.Write(extra: [Table(symbols: 257, (15, 2), (16, 255))]));
    }

    [Test]
    public void ACodeTableThatCountsMoreThanItHolds_IsRefused() =>
        AssertRefused(TinyPhoto.Write(extra: [Table(symbols: 2, (8, 5))]));

    [Test]
    public void ACodeTableCutOffInItsCounts_IsRefused() =>
        AssertRefused(TinyPhoto.Write(extra: [TinyPhoto.Segment(0xC4, [0, 0, 0])]));

    [Test]
    public void ACodeTableWithMoreCodesThanItsBitsCanName_IsRefused()
    {
        AssertWalked(TinyPhoto.Write(extra: [Table(symbols: 2, (1, 2))]));
        AssertRefused(TinyPhoto.Write(extra: [Table(symbols: 3, (1, 2), (10, 1))]));
    }

    [Test]
    public void AFirstValueStepOfTwelveBits_IsRefused()
    {
        AssertWalked(TinyPhoto.Write(steps: [2000, -2000]));
        AssertRefused(TinyPhoto.Write(steps: [2000, -2048]));
    }

    [Test]
    public void AnyOtherValueOfElevenBits_IsRefused()
    {
        AssertWalked(TinyPhoto.Write(rest: [0x0A, 0]));
        AssertRefused(TinyPhoto.Write(rest: [0x0B, 0]));
    }

    [Test]
    public void ABlockOfMoreThan64Values_IsRefused() =>
        AssertRefused(TinyPhoto.Write(rest: [0xF0, 0xF0, 0xF0, 0xF1, 0]));

    [TestCase(2047, 1)]
    [TestCase(-2047, -1)]
    public void ARunningFirstValuePast2047_IsRefused(int first, int step)
    {
        AssertWalked(TinyPhoto.Write(steps: [first]));
        AssertRefused(TinyPhoto.Write(steps: [first, step]));
    }

    [Test]
    public void AnEndMarkThatIsNotTheLastTwoBytes_IsRefused() => AssertRefused([.. TinyPhoto.Write(), 0]);

    [Test]
    public void AByteMoreThanTheSizeAsks_IsRefused()
    {
        var file = TinyPhoto.Write();

        AssertRefused([.. file[..^2], 0xFE, 0xFF, 0xD9]);
    }

    [TestCase(0xC2, TestName = "A picture in several passes is refused")]
    [TestCase(0xC9, TestName = "A picture with another kind of code is refused")]
    public void AnotherKindOfPicture_IsRefused(int marker) =>
        AssertRefused(TinyPhoto.Write(extra: [TinyPhoto.Segment((byte)marker, [8, 0, 16, 0, 16, 1, 1, 0x11, 0])]));

    [Test]
    public void APictureWithRestartMarkers_IsRefused() =>
        AssertRefused(TinyPhoto.Write(extra: [TinyPhoto.Segment(0xDD, [0, 4])]));

    [Test]
    public void APictureWithColourAtFullSize_IsRefused()
    {
        var size = TinyPhoto.Segment(0xC0, [8, 0, 16, 0, 16, 3, 1, 0x11, 0, 2, 0x11, 1, 3, 0x11, 1]);
        var file = TinyPhoto.Write();
        var at = file.AsSpan().IndexOf([(byte)0xFF, (byte)0xC0]);
        size.CopyTo(file, at);

        AssertRefused(file);
    }

    /// <summary>A table given first and then given again rightly, so only its own limit can refuse it.</summary>
    private static byte[] Table(int symbols, params (int Length, int Count)[] codes)
    {
        var counts = new byte[16];
        foreach (var (length, count) in codes)
            counts[length - 1] = (byte)count;

        return TinyPhoto.Segment(0xC4, [0, .. counts, .. new byte[symbols]]);
    }

    /// <summary>The picture's head is read and its blocks walked.</summary>
    private static void AssertWalked(byte[] file) =>
        Assert.That(Walk(file).LastValues, Has.Count.EqualTo(3));

    /// <summary>The picture is refused as unknown, and with nothing else.</summary>
    private static void AssertRefused(byte[] file) =>
        Assert.That(() => Walk(file), Throws.TypeOf<UnknownPhotoException>());

    /// <summary>Reads the head and walks to the end.</summary>
    private static PhotoWalk.PhotoEnd Walk(byte[] file) =>
        PhotoWalk.WalkToTheEnd(file, PhotoHeadReader.Read(file), CancellationToken.None);
}
