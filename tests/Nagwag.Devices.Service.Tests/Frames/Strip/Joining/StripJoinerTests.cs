using Nagwag.Devices.Service.Frames.Strip.Jpeg;
using Nagwag.Devices.Service.Frames.Strip.Joining;
using Nagwag.Devices.Service.Tests.Frames.Strip.Jpeg;
using Nagwag.Testing;

namespace Nagwag.Devices.Service.Tests.Frames.Strip.Joining;

/// <summary>A joined photo is the photo, block for block, with the strip under it, or there is none.</summary>
public sealed class StripJoinerTests
{
    private const string Sign = "tests/Nagwag.Bench.Testing/Pictures/sign.jpg";
    private const string FromTheCamera =
        "hardware/eye/bench/2026-12-20-camera-ir-and-colour/photos/colour-test.jpg";

    private const int MostPhotoBytes = 3 * 1024 * 1024;

    /// <summary>Joining changes no block of the photo, writes the strip's own, and adds its height.</summary>
    [TestCase(Sign, 1280, 720)]
    [TestCase(FromTheCamera, 4608, 2592)]
    public void AJoinedPhoto_KeepsEveryBlock_AndGrowsByTheStrip(string path, int width, int height)
    {
        var photo = Read(path);
        var strip = Strips.Mixed(width, 61);

        var joined = StripJoiner.Join(photo, strip, CancellationToken.None);

        Assert.That(BlockReading.HeightIn(joined), Is.EqualTo(height + 61));
        var before = BlockReading.ValuesIn(photo);
        var after = BlockReading.ValuesIn(joined);
        Assert.Multiple(() =>
        {
            Assert.That(after.AsSpan(0, before.Length).SequenceEqual(before), Is.True, "the photo's blocks");
            Assert.That(after.AsSpan(before.Length).SequenceEqual(strip.Values.Span), Is.True, "the strip's blocks");
        });
    }

    /// <summary>The Exif, with its preview that has no strip, goes, and one JFIF mark stands first.</summary>
    [TestCase(Sign, 1280)]
    [TestCase(FromTheCamera, 4608)]
    public void AJoinedPhoto_HasNoExif_AndOneJfifMark(string path, int width)
    {
        var joined = StripJoiner.Join(Read(path), Strips.Plain(width, 61), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(joined.AsSpan().IndexOf("Exif\0"u8), Is.EqualTo(-1));
            Assert.That(joined.AsSpan().IndexOf("JFIF\0"u8), Is.EqualTo(6), "right after the start");
            Assert.That(joined.AsSpan().Count("JFIF\0"u8), Is.EqualTo(1));
        });
    }

    /// <summary>A cancelled call gets no picture.</summary>
    [Test]
    public void ACancelledCall_GetsNoPicture()
    {
        var cancelled = new CancellationToken(canceled: true);

        Assert.That(() => StripJoiner.Join(TinyPhoto.Write(), Strips.Plain(16, 16), cancelled),
            Throws.InstanceOf<OperationCanceledException>());
    }

    /// <summary>A photo of 3 MiB is joined, and one a byte larger is refused.</summary>
    [Test]
    public void APhotoPast3MiB_IsRefused()
    {
        var strip = Strips.Plain(16, 16);

        var joined = StripJoiner.Join(PhotoOf(MostPhotoBytes), strip, CancellationToken.None);

        Assert.That(BlockReading.HeightIn(joined), Is.EqualTo(32));
        Assert.That(() => StripJoiner.Join(PhotoOf(MostPhotoBytes + 1), strip, CancellationToken.None),
            Throws.TypeOf<UnknownPhotoException>());
    }

    /// <summary>A strip that would make the result more than 128 KiB longer than the photo is refused.</summary>
    [Test]
    public void AResultPastItsRoom_IsRefused() =>
        AssertRefused(Read(Sign), Strips.Dense(1280, 61));

    /// <summary>A photo whose tables have no code for one of the strip's symbols gets no strip.</summary>
    [Test]
    public void APhotoWithoutACodeTheStripNeeds_IsRefused() =>
        AssertRefused(TinyPhoto.Write(), Strips.Mixed(16, 16));

    /// <summary>A strip made for another width is never joined.</summary>
    [Test]
    public void AStripOfAnotherWidth_IsRefused() => AssertRefused(TinyPhoto.Write(), Strips.Plain(32, 16));

    /// <summary>A strip's size and values are checked as it is made.</summary>
    [TestCase(0, 16, 0, 0)]
    [TestCase(24, 16, 384, 0)]
    [TestCase(16, 0, 0, 0)]
    [TestCase(16, 257, 6528, 0)]
    [TestCase(16, 16, 383, 0)]
    [TestCase(16, 16, 768, 0)]
    [TestCase(16, 16, 384, 1024)]
    [TestCase(16, 16, 384, -1024)]
    public void AStripThatDoesNotAddUp_CannotBeMade(int width, int height, int count, int value)
    {
        var values = new short[count];
        if (count > 0)
            values[^1] = (short)value;

        Assert.That(() => new StripBlocks(width, height, values), Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    /// <summary>The photo's bytes.</summary>
    private static byte[] Read(string path) => File.ReadAllBytes(RepositoryFolder.PathOf(path));

    /// <summary>A tiny photo filled out with comments to exactly this many bytes.</summary>
    private static byte[] PhotoOf(int bytes)
    {
        const int Body = 65000;
        var spare = bytes - TinyPhoto.Write().Length;
        var comments = Enumerable.Repeat(TinyPhoto.Segment(0xFE, new byte[Body]), spare / (Body + 4)).ToList();
        comments.Add(TinyPhoto.Segment(0xFE, new byte[spare % (Body + 4) - 4]));
        return TinyPhoto.Write(extra: [.. comments]);
    }

    /// <summary>No picture comes out, only the one refusal.</summary>
    private static void AssertRefused(byte[] photo, StripBlocks strip) =>
        Assert.That(() => StripJoiner.Join(photo, strip, CancellationToken.None),
            Throws.TypeOf<UnknownPhotoException>());
}
