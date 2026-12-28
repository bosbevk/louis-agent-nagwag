using Nagwag.Devices.Service.Frames.Strip;
using Nagwag.Devices.Service.Frames.Strip.Drawing;
using Nagwag.Devices.Service.Frames.Strip.Jpeg;
using Nagwag.Devices.Service.Frames.Strip.Words;
using Nagwag.Devices.Service.Tests.Frames.Strip.Joining;

namespace Nagwag.Devices.Service.Tests.Frames.Strip.Drawing;

/// <summary>The real painter: the strip it puts under a photo, and the photos it gives none.</summary>
public sealed class JoinedStripPainterTests
{
    private const string Longest = "24 September 2026, 23:59";

    /// <summary>The brightness of the strip's ground, #141418.</summary>
    private const double Ground = 20.5;

    private static readonly DateTimeOffset Taken = new(2026, 12, 24, 14, 35, 0, TimeSpan.Zero);

    /// <summary>
    /// The photo keeps every block, gets 61 rows more, and they are the dark ground with the name at the left and the
    /// time at the right. The time is in English whatever language the computer speaks.
    /// </summary>
    [Test]
    [SetCulture("de-DE")]
    public void ACameraPhoto_GetsItsStripUnderIt()
    {
        var photo = FlatPhoto.Write(2304, 1296);
        var words = new StripLabel(TimeZoneInfo.Utc, false).WordsFor(Taken);

        var painted = new JoinedStripPainter().Paint(photo, words, CancellationToken.None);

        var joined = painted.Jpeg.ToArray();
        Assert.That((painted.PhotoRows, painted.StripRows), Is.EqualTo((1296, 61)));
        Assert.That(BlockReading.HeightIn(joined), Is.EqualTo(1357));
        var before = BlockReading.ValuesIn(photo);
        Assert.That(BlockReading.ValuesIn(joined).AsSpan(0, before.Length).SequenceEqual(before), Is.True);
        var blocks = StripReading.BlocksOf(photo, joined, 2304, 1296);
        Assert.Multiple(() =>
        {
            Assert.That(Brightest(blocks, 600, 1800), Is.EqualTo(Ground).Within(1.5), "the ground");
            Assert.That(Brightest(blocks, 0, 300), Is.GreaterThan(100), "the name");
            Assert.That(Brightest(blocks, 2000, 2304), Is.GreaterThan(100), "the time");
        });
    }

    /// <summary>"Pretend" stands after the name on a pretend camera's photo, and nothing stands there else.</summary>
    [TestCase(false, 200, 290)]
    [TestCase(true, 390, 480)]
    public void Pretend_ShowsOnlyWhenAskedFor(bool isPretend, int from, int to)
    {
        var photo = FlatPhoto.Write(2304, 1296);
        var words = new StripWords("24 December 2026, 14:35", isPretend);

        var painted = new JoinedStripPainter().Paint(photo, words, CancellationToken.None);

        var lit = StripReading.BlocksOf(photo, painted.Jpeg.ToArray(), 2304, 1296)
            .Where(block => block.X < 1000 && block.Y >= 8 && block.Brightness > Ground + 10)
            .Select(block => block.X)
            .DefaultIfEmpty(0)
            .Max();
        Assert.That(lit, Is.InRange(from, to));
    }

    /// <summary>A pretend photo of the camera's narrowest width keeps its words whole at their smallest.</summary>
    [Test]
    public void APhotoJustWideEnough_HasItsStrip()
    {
        var words = new StripWords("24 December 2026, 14:35", true);

        var painted = new JoinedStripPainter().Paint(FlatPhoto.Write(368, 208), words, CancellationToken.None);

        Assert.That(painted.StripRows, Is.EqualTo(24));
    }

    /// <summary>A photo too narrow for the words, or so large that no letters are big enough, gets no strip.</summary>
    [TestCase(352, 208)]
    [TestCase(4608, 2592)]
    public void APhotoNoLettersFit_GetsNoStrip(int width, int height) =>
        Assert.That(
            () => new JoinedStripPainter()
                .Paint(FlatPhoto.Write(width, height), new StripWords(Longest, true), CancellationToken.None),
            Throws.InstanceOf<UnknownPhotoException>());

    /// <summary>
    /// Missing letters are found out only as a strip is painted, so the Eye starts and its photos come without one.
    /// </summary>
    [Test]
    public void AMissingSheet_FailsTheDrawingAlone()
    {
        var painter = new JoinedStripPainter(Path.Combine(TestContext.CurrentContext.TestDirectory, "no-letters"));

        Assert.That(
            () => painter.Paint(FlatPhoto.Write(368, 208), new StripWords(Longest, false), CancellationToken.None),
            Throws.InstanceOf<IOException>());
    }

    /// <summary>A sheet cut short is refused, never drawn from.</summary>
    [Test]
    public void ADamagedSheet_FailsTheDrawing()
    {
        var folder = Directory.CreateTempSubdirectory("nagwag-letters-").FullName;
        try
        {
            var whole = File.ReadAllBytes(Path.Combine(JoinedStripPainter.BesideTheProgram, "strip-24.pgm"));
            File.WriteAllBytes(Path.Combine(folder, "strip-24.pgm"), whole[..(whole.Length / 2)]);
            var painter = new JoinedStripPainter(folder);

            Assert.That(
                () => painter.Paint(FlatPhoto.Write(368, 208), new StripWords(Longest, false), CancellationToken.None),
                Throws.TypeOf<InvalidDataException>());
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    /// <summary>A drawing nobody waits for any more stops with no picture.</summary>
    [Test]
    public void AnEndedToken_StopsTheDrawing() =>
        Assert.That(
            () => new JoinedStripPainter().Paint(
                FlatPhoto.Write(368, 208), new StripWords(Longest, false), new CancellationToken(canceled: true)),
            Throws.InstanceOf<OperationCanceledException>());

    /// <summary>The brightest block under the hairline between these two places.</summary>
    private static double Brightest(IReadOnlyList<StripReading.Block> blocks, int from, int to) =>
        blocks.Where(block => block.X >= from && block.X < to && block.Y >= 8).Max(block => block.Brightness);
}
