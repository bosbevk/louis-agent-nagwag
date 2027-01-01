using Nagwag.Pictures.Cutting;
using Nagwag.Pictures.Marking;
using Nagwag.Pictures.Opening;
using SkiaSharp;
using Drawn = Nagwag.Pictures.Tests.Cutting.Pictures;

namespace Nagwag.Pictures.Tests.Marking;

/// <summary>
/// What a person would notice of a marked copy: a thin broken purple line round each box, a purple plate for its words
/// that shows on dark and on bright, and a strip nothing was drawn over. The letters' shapes are never looked at, since
/// a computer may have no typeface at all.
/// </summary>
public sealed class PictureMarkerTests
{
    private const string Note = "The AI's marks. Pointers, not proof.";

    private static readonly PictureBox Box = new(400, 400, 900, 900);

    /// <summary>The line is purple, only a few pixels thick and has gaps where the photo shows.</summary>
    [TestCase((byte)15)]
    [TestCase((byte)245)]
    public void ABox_HasAThinBrokenPurpleLine(byte tone)
    {
        using var marked = MarkOne(tone, "man 1");

        var rows = Enumerable.Range(394, 24).Where(row => Count(marked, Across(row), IsPurple) > 200).ToList();

        Assert.That(rows, Has.Count.InRange(2, 5));
        Assert.That(Count(marked, Across(rows[rows.Count / 2]), colour => IsNear(colour, tone)), Is.InRange(100, 300));
    }

    /// <summary>A light edge beside the line keeps it in sight on a dark photo.</summary>
    [Test]
    public void TheLine_HasALightEdge()
    {
        using var marked = MarkOne(15, "man 1");

        var mostLight = Enumerable.Range(394, 24).Max(row => Count(marked, Across(row), IsLight));

        Assert.That(mostLight, Is.GreaterThan(150));
    }

    /// <summary>The words stand on a purple plate right above their box.</summary>
    [TestCase((byte)15)]
    [TestCase((byte)245)]
    public void ALabel_StandsOnAPurplePlate(byte tone)
    {
        using var marked = MarkOne(tone, "man 1");

        Assert.That(Count(marked, SKRectI.Create(402, 362, 60, 36), IsPurple), Is.GreaterThan(1000));
    }

    /// <summary>For a photo shown small the plate is twice as high, and the line twice as thick.</summary>
    [Test]
    public void DrawnLarger_LineAndPlateGrowAlike([Values(1, 2)] int times)
    {
        using var marked = Drawn.Open(
            PictureMarker.Mark(Drawn.Grey(2304, 1296, 15), 0, [new LabelledBox(Box, "man 1")], "", times));

        var plate = Enumerable.Range(Box.Top - 120, 120)
            .Count(row => Count(marked, SKRectI.Create(Box.Left + 2, row, 60, 1), IsPurple) > 20);
        var line = Enumerable.Range(Box.Top, 30).Count(row => Count(marked, Across(row), IsPurple) > 200);

        Assert.That(plate, Is.InRange(30 * times, 50 * times));
        Assert.That(line, Is.InRange(2 * times, 4 * times));
    }

    /// <summary>A word no typeface may have, half a letter and no words at all stop nothing.</summary>
    [TestCase("\U00013000\U0001F98A")]
    [TestCase("\uD800")]
    public void WordsThatCannotBeDrawn_StillGetAPlate(string label)
    {
        using var marked = MarkOne(15, label);

        Assert.That(Count(marked, SKRectI.Create(402, 362, 30, 36), IsPurple), Is.GreaterThan(200));
    }

    /// <summary>
    /// The copy has the photo's size, the note stands above the strip, and a box down to the strip draws nothing on it.
    /// </summary>
    [Test]
    public void TheStrip_StaysAsItWas()
    {
        var photo = Drawn.Draw(1152, 700, canvas =>
        {
            canvas.Clear(new SKColor(120, 120, 120));
            Drawn.Patch(canvas, 0, 640, 1152, 60, SKColors.Black);
        });
        LabelledBox[] boxes = [new(new PictureBox(0, 500, 1152, 640), "B")];

        using var marked = Drawn.Open(PictureMarker.Mark(photo, 60, boxes, Note));

        Assert.That((marked.Width, marked.Height), Is.EqualTo((1152, 700)));
        Assert.That(Count(marked, SKRectI.Create(0, 644, 1152, 56), colour => !IsNear(colour, 0)), Is.Zero);
        Assert.That(Count(marked, SKRectI.Create(4, 620, 100, 16), IsPurple), Is.GreaterThan(800));
    }

    /// <summary>A box outside the photo or on its strip is refused, as the cutter refuses one.</summary>
    [TestCase(0, 0, 401, 100)]
    [TestCase(0, 100, 100, 201)]
    public void ABoxOutsideThePhoto_IsRefused(int left, int top, int right, int bottom)
    {
        LabelledBox[] boxes = [new(new PictureBox(left, top, right, bottom), "A")];

        Assert.That(() => PictureMarker.Mark(Drawn.Grey(400, 240, 90), 40, boxes, ""),
            Throws.TypeOf<PictureRefusedException>()
                .With.Property(nameof(PictureRefusedException.Fault)).EqualTo(PictureFault.BoxOutside));
    }

    /// <summary>What isn't a whole JPEG is refused.</summary>
    [Test]
    public void WhatIsNoPhoto_IsRefused() =>
        Assert.That(() => PictureMarker.Mark([0xFF, 0xD8, 0xFF, 0xD9], 0, [], Note),
            Throws.TypeOf<PictureRefusedException>()
                .With.Property(nameof(PictureRefusedException.Fault)).EqualTo(PictureFault.Unreadable));

    /// <summary>The Eye's own size of photo in one tone, with one box marked on it.</summary>
    private static SKBitmap MarkOne(byte tone, string label) => Drawn.Open(
        PictureMarker.Mark(Drawn.Grey(2304, 1296, tone), 0, [new LabelledBox(Box, label)], ""));

    /// <summary>One row of pixels along the box's upper side.</summary>
    private static SKRectI Across(int row) => SKRectI.Create(Box.Left, row, Box.Right - Box.Left, 1);

    /// <summary>How many pixels of this area are so.</summary>
    private static int Count(SKBitmap picture, SKRectI area, Func<SKColor, bool> isSo) =>
        Enumerable.Range(area.Left, area.Width)
            .Sum(x => Enumerable.Range(area.Top, area.Height).Count(y => isSo(picture.GetPixel(x, y))));

    /// <summary>The marks' purple, give or take what a JPEG does to it.</summary>
    private static bool IsPurple(SKColor colour) => colour.Blue > 190 && colour.Blue - colour.Red > 60 &&
        colour.Blue - colour.Green > 90;

    /// <summary>As light as paper.</summary>
    private static bool IsLight(SKColor colour) => colour is { Red: > 180, Green: > 180, Blue: > 180 };

    /// <summary>Still the grey it was.</summary>
    private static bool IsNear(SKColor colour, byte tone) => Math.Abs(colour.Red - tone) < 12 &&
        Math.Abs(colour.Green - tone) < 12 && Math.Abs(colour.Blue - tone) < 12;
}
