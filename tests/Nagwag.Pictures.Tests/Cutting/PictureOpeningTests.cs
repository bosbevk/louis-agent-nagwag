using System.Buffers.Binary;
using Nagwag.Pictures.Cutting;
using Nagwag.Pictures.Opening;
using SkiaSharp;

namespace Nagwag.Pictures.Tests.Cutting;

/// <summary>What leaves the source photo behind and which JPEGs are refused before a cut.</summary>
public sealed class PictureOpeningTests
{
    /// <summary>The bright pink strip runs along the bottom and is kept out of the picture's coordinates.</summary>
    [Test]
    public void TheBottomStrip_StaysOutOfEveryCut()
    {
        var jpeg = Pictures.Draw(80, 64, canvas =>
        {
            canvas.Clear(SKColors.Black);
            Pictures.Patch(canvas, 0, 48, 80, 16, SKColors.Magenta);
        });
        var picture = new CutOrder(new PictureBox(0, 0, 80, 48), 80);
        var cut = PictureCutter.Cut(jpeg, 16, picture);
        using var image = Pictures.Open(cut.Jpeg);
        Assert.That((image.Width, image.Height), Is.EqualTo((80, 48)));
        Assert.That(image.GetPixel(40, 47).Red, Is.LessThan(30));

        var intoStrip = new CutOrder(new PictureBox(0, 0, 80, 49), 80);
        var error = Assert.Throws<PictureRefusedException>(() => PictureCutter.Cut(jpeg, 16, intoStrip));
        Assert.That(error!.Fault, Is.EqualTo(PictureFault.BoxOutside));
        Assert.Throws<PictureRefusedException>(() => PictureCutter.Cut(jpeg, 64, picture));

        var bottom = new CutOrder(new PictureBox(79, 63, 80, 64), 80);
        using var dot = Pictures.Open(PictureCutter.Cut(jpeg, 0, bottom).Jpeg);
        Assert.That((dot.Width, dot.Height), Is.EqualTo((1, 1)));
        Assert.That(dot.GetPixel(0, 0).Red, Is.GreaterThan(220));
        Assert.That(dot.GetPixel(0, 0).Blue, Is.GreaterThan(220));
    }

    /// <summary>Even a whole picture comes back freshly encoded, without the original's comment.</summary>
    [Test]
    public void TheOriginal_KeepsItsCommentToItself()
    {
        var plain = Pictures.Grey(80, 64, 25);
        var note = "Nagwag-private-comment"u8.ToArray();
        byte[] jpeg = [0xff, 0xd8, 0xff, 0xfe, 0, (byte)(note.Length + 2), .. note, .. plain[2..]];
        var before = jpeg.ToArray();
        Assert.That(jpeg.AsSpan().IndexOf(note), Is.GreaterThanOrEqualTo(0));

        foreach (var box in new[] { new PictureBox(8, 8, 40, 40), new PictureBox(0, 0, 80, 64) })
        {
            var cut = PictureCutter.Cut(jpeg, 0, new CutOrder(box, 80));
            Assert.That(jpeg, Is.EqualTo(before));
            Assert.That(cut.Jpeg.AsSpan().IndexOf(note), Is.EqualTo(-1));
        }
    }

    /// <summary>Missing pixels or impossible dimensions refuse one ask and leave the next one free to work.</summary>
    [Test]
    public void AnIncompleteOrHugeJpeg_IsRefusedAndTheNextOneWorks()
    {
        var good = Pictures.Grey(320, 240, 75);
        var order = new CutOrder(new PictureBox(0, 0, 320, 240), 320);
        var scan = good.AsSpan().IndexOf(new byte[] { 0xff, 0xda });
        Assert.That(scan, Is.Positive);
        var shortPhoto = good[..((scan + good.Length) / 2)];
        var shortFault = Assert.Throws<PictureRefusedException>(() => PictureCutter.Cut(shortPhoto, 0, order));
        Assert.That(shortFault!.Fault, Is.EqualTo(PictureFault.Unreadable));
        Assert.Throws<PictureRefusedException>(() => PictureCutter.Cut(good[..^1], 0, order));

        var huge = good.ToArray();
        var frame = huge.AsSpan().IndexOf(new byte[] { 0xff, 0xc0 });
        Assert.That(frame, Is.Positive);
        BinaryPrimitives.WriteUInt16BigEndian(huge.AsSpan(frame + 5), 60000);
        BinaryPrimitives.WriteUInt16BigEndian(huge.AsSpan(frame + 7), 60000);
        var hugeFault = Assert.Throws<PictureRefusedException>(() => PictureCutter.Cut(huge, 0, order));
        Assert.That(hugeFault!.Fault, Is.EqualTo(PictureFault.TooLarge));

        Assert.That(PictureCutter.Cut(good, 0, order).Size, Is.EqualTo(new PictureSize(320, 240)));
    }
}
