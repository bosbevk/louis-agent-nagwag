using Nagwag.Devices.Service.Frames.Strip.Jpeg;

namespace Nagwag.Devices.Service.Tests.Frames.Strip.Jpeg;

/// <summary>Each limit of the walk: a picture at it is walked, and one past it is refused as unknown.</summary>
public sealed class PhotoBoundsTests
{
    /// <summary>The smallest and the largest size are walked.</summary>
    [TestCase(16, 16)]
    [TestCase(4608, 2592)]
    public void ASizeAtTheLimit_IsWalked(int width, int height) => AssertWalked(TinyPhoto.Write(width, height));

    /// <summary>A size past the largest, of nought or not of whole groups is refused.</summary>
    [TestCase(4624, 16)]
    [TestCase(16, 2608)]
    [TestCase(0, 16)]
    [TestCase(16, 0)]
    [TestCase(24, 16)]
    [TestCase(16, 8)]
    public void ASizeThatIsNot_IsRefused(int width, int height) => AssertRefused(TinyPhoto.Write(width, height));

    /// <summary>A segment's length counts its own two bytes.</summary>
    [Test]
    public void ASegmentShorterThanItsOwnLength_IsRefused() =>
        AssertRefused(TinyPhoto.Write(extra: [[0xFF, 0xFE, 0, 1]]));

    /// <summary>A segment ends inside the file.</summary>
    [Test]
    public void ASegmentThatRunsPastTheFile_IsRefused() =>
        AssertRefused(TinyPhoto.Write(extra: [[0xFF, 0xFE, 0xFF, 0xFF]]));

    /// <summary>A head of many segments is read no further than the sixty-fourth.</summary>
    [Test]
    public void SixtyFourSegments_AreRead_AndOneMoreIsRefused()
    {
        // The tiny photo has seven of its own, the start of its data among them.
        var comment = TinyPhoto.Segment(0xFE, []);

        AssertWalked(TinyPhoto.Write(extra: [.. Enumerable.Repeat(comment, 57)]));
        AssertRefused(TinyPhoto.Write(extra: [.. Enumerable.Repeat(comment, 58)]));
    }

    /// <summary>A table never has more symbols than a byte can name.</summary>
    [Test]
    public void ACodeTableOfMoreThan256Symbols_IsRefused()
    {
        AssertWalked(TinyPhoto.Write(extra: [Table(symbols: 256, (15, 1), (16, 255))]));
        AssertRefused(TinyPhoto.Write(extra: [Table(symbols: 257, (15, 2), (16, 255))]));
    }

    /// <summary>A table holds the symbols it counts.</summary>
    [Test]
    public void ACodeTableThatCountsMoreThanItHolds_IsRefused() =>
        AssertRefused(TinyPhoto.Write(extra: [Table(symbols: 2, (8, 5))]));

    /// <summary>A table holds all sixteen counts.</summary>
    [Test]
    public void ACodeTableCutOffInItsCounts_IsRefused() =>
        AssertRefused(TinyPhoto.Write(extra: [TinyPhoto.Segment(0xC4, [0, 0, 0])]));

    /// <summary>A table counts no more codes of a length than are left of it.</summary>
    [Test]
    public void ACodeTableWithMoreCodesThanItsBitsCanName_IsRefused()
    {
        AssertWalked(TinyPhoto.Write(extra: [Table(symbols: 2, (1, 2))]));
        AssertRefused(TinyPhoto.Write(extra: [Table(symbols: 3, (1, 2), (10, 1))]));
    }

    /// <summary>A rounding table is whole, of 8 bits and numbered 0 or 1.</summary>
    [TestCase(0x00, 63)]
    [TestCase(0x10, 64)]
    [TestCase(0x02, 64)]
    public void ARoundingTableThatIsNot_IsRefused(int kind, int values) =>
        AssertRefused(TinyPhoto.Write(extra: [TinyPhoto.Segment(0xDB, [(byte)kind, .. new byte[values]])]));

    /// <summary>A picture without the colour's rounding table is refused.</summary>
    [Test]
    public void APictureWithoutItsSecondRoundingTable_IsRefused()
    {
        var file = TinyPhoto.Write();
        var at = file.AsSpan().IndexOf([(byte)0xFF, (byte)0xDB]);
        file[at + 4 + 65] = 0;

        AssertRefused(file);
    }

    /// <summary>The head keeps both rounding tables as the file has them.</summary>
    [Test]
    public void TheRoundingTables_AreKept()
    {
        var head = PhotoHeadReader.Read(TinyPhoto.Write());

        Assert.That(head.Roundings,
            Is.EqualTo(new[] { Enumerable.Repeat((byte)3, 64), Enumerable.Repeat((byte)5, 64) }));
    }

    /// <summary>A picture gives its size once.</summary>
    [Test]
    public void APictureThatGivesItsSizeTwice_IsRefused() =>
        AssertRefused(TinyPhoto.Write(
            extra: [TinyPhoto.Segment(0xC0, [8, 0, 16, 0, 16, 3, 1, 0x22, 0, 2, 0x11, 1, 3, 0x11, 1])]));

    /// <summary>A first value's step has at most eleven bits.</summary>
    [Test]
    public void AFirstValueStepOfTwelveBits_IsRefused()
    {
        AssertWalked(TinyPhoto.Write(steps: [2000, -2000]));
        AssertRefused(TinyPhoto.Write(steps: [2000, -2048]));
    }

    /// <summary>Any other value has at most ten bits.</summary>
    [Test]
    public void AnyOtherValueOfElevenBits_IsRefused()
    {
        AssertWalked(TinyPhoto.Write(rest: [0x0A, 0]));
        AssertRefused(TinyPhoto.Write(rest: [0x0B, 0]));
    }

    /// <summary>A block has no more than sixty-four values.</summary>
    [Test]
    public void ABlockOfMoreThan64Values_IsRefused() =>
        AssertRefused(TinyPhoto.Write(rest: [0xF0, 0xF0, 0xF0, 0xF1, 0]));

    /// <summary>A first value stays within its reach, however small its steps.</summary>
    [TestCase(2047, 1)]
    [TestCase(-2047, -1)]
    public void ARunningFirstValuePast2047_IsRefused(int first, int step)
    {
        AssertWalked(TinyPhoto.Write(steps: [first]));
        AssertRefused(TinyPhoto.Write(steps: [first, step]));
    }

    /// <summary>Nothing follows the end mark.</summary>
    [Test]
    public void AnEndMarkThatIsNotTheLastTwoBytes_IsRefused() => AssertRefused([.. TinyPhoto.Write(), 0]);

    /// <summary>The data ends where the size says it does.</summary>
    [Test]
    public void AByteMoreThanTheSizeAsks_IsRefused()
    {
        var file = TinyPhoto.Write();

        AssertRefused([.. file[..^2], 0xFE, 0xFF, 0xD9]);
    }

    /// <summary>Only the plain kind of JPEG is read.</summary>
    [TestCase(0xC2, TestName = "A picture in several passes is refused")]
    [TestCase(0xC9, TestName = "A picture with another kind of code is refused")]
    public void AnotherKindOfPicture_IsRefused(int marker) =>
        AssertRefused(TinyPhoto.Write(extra: [TinyPhoto.Segment((byte)marker, [8, 0, 16, 0, 16, 1, 1, 0x11, 0])]));

    /// <summary>A picture with restart markers is refused.</summary>
    [Test]
    public void APictureWithRestartMarkers_IsRefused() =>
        AssertRefused(TinyPhoto.Write(extra: [TinyPhoto.Segment(0xDD, [0, 4])]));

    /// <summary>Colour must be at half size.</summary>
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
