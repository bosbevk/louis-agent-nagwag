using System.Diagnostics;
using Nagwag.Pictures.Collages;
using Nagwag.Pictures.Opening;
using SkiaSharp;
using Drawn = Nagwag.Pictures.Tests.Cutting.Pictures;
using static Nagwag.Pictures.Tests.Collages.Visit;

namespace Nagwag.Pictures.Tests.Collages;

/// <summary>What becomes of photos that can't be read or are too many, and that nothing is held on to.</summary>
public sealed class CollageLeftOutTests
{
    private static readonly byte[] Broken = [0xFF, 0xD8, 0xFF, 0xD9];

    /// <summary>One broken photo is left out by its number, and the others still go.</summary>
    [Test]
    public void ABrokenPhoto_IsLeftOut_AndTheOthersStillGo()
    {
        var collage = CollageMaker.Make(
            [Photo(1, SKColors.Red, InTheMiddle), Photo(2, Broken, InTheMiddle), Photo(3, SKColors.Blue, InTheMiddle)],
            Words);

        Assert.That(collage.LeftOut, Is.EqualTo(new[] { 2 }));
        Assert.That((collage.Size.Width, collage.Size.Height), Is.EqualTo((896, 480)));
        using var picture = Drawn.Open(collage.Jpeg);
        Assert.That(IsNear(Middle(picture, 0, 2), SKColors.Red), Is.True);
        Assert.That(IsNear(Middle(picture, 1, 2), SKColors.Blue), Is.True);
    }

    /// <summary>With fewer than two that can be read there is no collage, and that is said.</summary>
    [Test]
    public void FewerThanTwoPhotos_AreNoCollage()
    {
        CollagePhoto[] oneGood = [Photo(1, SKColors.Red), Photo(2, Broken), Photo(3, Broken)];
        CollagePhoto[] alone = [Photo(1, SKColors.Red)];

        foreach (var photos in new[] { oneGood, alone })
        {
            Assert.That(() => CollageMaker.Make(photos, Words),
                Throws.TypeOf<PictureRefusedException>()
                    .With.Property(nameof(PictureRefusedException.Fault)).EqualTo(PictureFault.TooFewPhotos));
        }
    }

    /// <summary>More than six is the caller's mistake: none is dropped without a word.</summary>
    [Test]
    public void MoreThanSix_AreRefused()
    {
        var photo = Photo(1, SKColors.Red);

        Assert.That(
            () => CollageMaker.Make([.. Enumerable.Repeat(photo, 7)], Words),
            Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    /// <summary>
    /// Twenty collages of six full photos open over a gigabyte of pixels in all. None of it may stay.
    /// </summary>
    [Test]
    [NonParallelizable]
    public void ManyCollages_KeepNoPictures()
    {
        CollagePhoto[] photos = [.. Enumerable.Range(1, 6).Select(number => Photo(number, SKColors.Red, InTheMiddle))];
        for (var warm = 0; warm < 2; warm++)
            CollageMaker.Make(photos, Words);
        var before = HeldBytes();

        for (var made = 0; made < 20; made++)
            CollageMaker.Make(photos, Words);

        Assert.That(HeldBytes() - before, Is.LessThan(300L * 1024 * 1024));
    }

    /// <summary>How much memory of its own the process holds now.</summary>
    private static long HeldBytes()
    {
        using var process = Process.GetCurrentProcess();
        return process.PrivateMemorySize64;
    }
}
