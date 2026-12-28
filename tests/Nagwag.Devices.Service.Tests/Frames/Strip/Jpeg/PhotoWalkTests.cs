using Nagwag.Devices.Service.Frames.Strip.Jpeg;
using Nagwag.Testing;

namespace Nagwag.Devices.Service.Tests.Frames.Strip.Jpeg;

/// <summary>The walk finds where a whole picture's coded data stops.</summary>
public sealed class PhotoWalkTests
{
    private const string Sign = "tests/Nagwag.Bench.Testing/Pictures/sign.jpg";

    /// <summary>A photo the Eye's camera took, whose Exif holds a small preview with an end mark of its own.</summary>
    private const string FromTheCamera =
        "hardware/eye/bench/2026-12-20-camera-ir-and-colour/photos/colour-test.jpg";

    /// <summary>A whole photo is walked to its end mark, ours and one from the camera.</summary>
    [TestCase(Sign, 1280, 720)]
    [TestCase(FromTheCamera, 4608, 2592)]
    public void APhoto_IsWalkedToItsEndMark(string path, int width, int height)
    {
        var file = File.ReadAllBytes(RepositoryFolder.PathOf(path));

        var head = PhotoHeadReader.Read(file);
        var end = PhotoWalk.WalkToTheEnd(file, head, CancellationToken.None);

        Assert.That((head.Width, head.Height), Is.EqualTo((width, height)));
        AssertEndsAtTheEndMark(file, end);
    }

    /// <summary>The camera's preview ends with a mark of its own, which is not the photo's.</summary>
    [Test]
    public void APreviewInTheExif_IsSteppedOver_ItsEndMarkNotTakenForThePhotos()
    {
        var file = File.ReadAllBytes(RepositoryFolder.PathOf(FromTheCamera));
        var firstEndMark = file.AsSpan().IndexOf([(byte)0xFF, (byte)0xD9]);

        var head = PhotoHeadReader.Read(file);

        Assert.Multiple(() =>
        {
            Assert.That(firstEndMark, Is.Positive.And.LessThan(file.Length - 2), "the preview's end mark");
            Assert.That(head.DataAt, Is.GreaterThan(firstEndMark), "the data starts after the preview");
        });
    }

    /// <summary>A cancelled call is heard as the walk starts a row.</summary>
    [Test]
    public void ACancelledCall_StopsTheWalk()
    {
        var file = TinyPhoto.Write();
        var head = PhotoHeadReader.Read(file);

        var cancelled = new CancellationToken(canceled: true);

        Assert.That(() => PhotoWalk.WalkToTheEnd(file, head, cancelled),
            Throws.InstanceOf<OperationCanceledException>());
    }

    /// <summary>The end names the last coded byte and its used bits, with only filler before the mark.</summary>
    private static void AssertEndsAtTheEndMark(byte[] file, PhotoWalk.PhotoEnd end)
    {
        Assert.That(end.WholeBytes, Is.InRange(file.Length - 4, file.Length - 2));
        Assert.That(end.LastValues, Has.Count.EqualTo(3));
        if (end.OpenCount == 0)
        {
            Assert.That(end.WholeBytes, Is.EqualTo(file.Length - 2));
            return;
        }

        var filler = 8 - end.OpenCount;
        var last = file[end.WholeBytes];
        Assert.That(last, Is.EqualTo((byte)(end.OpenBits << filler | (1u << filler) - 1)));
        Assert.That(end.WholeBytes + (last == 0xFF ? 2 : 1), Is.EqualTo(file.Length - 2));
    }
}
