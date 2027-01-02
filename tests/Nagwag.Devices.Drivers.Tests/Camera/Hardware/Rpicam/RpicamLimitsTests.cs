using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam;

/// <summary>
/// The camera's limits hold together and are the provisional ones the plan set; every working number of a still is
/// refused outside them, by name, and the adapter won't be made with one; and only a long enough, marked JPEG is whole.
/// </summary>
public sealed class RpicamLimitsTests
{
    private static readonly RpicamLimits Limits = RpicamLimits.Provisional;

    /// <summary>The protections are the plan's provisional values.</summary>
    [Test]
    public void TheProvisionalProtections_AreThePlansValues()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Limits.JpegCeilingBytes, Is.EqualTo(8 * 1024 * 1024));
            Assert.That(Limits.SmallestJpegBytes, Is.EqualTo(1024));
            Assert.That(Limits.StderrKeptBytes, Is.EqualTo(16 * 1024));
            Assert.That(Limits.AskBound, Is.EqualTo(TimeSpan.FromSeconds(3)));
            Assert.That(Limits.ReapBound, Is.EqualTo(TimeSpan.FromSeconds(2)));
            Assert.That(Limits.LeftoverWait, Is.EqualTo(TimeSpan.FromSeconds(5)));
            Assert.That(Limits.TimeoutMargin, Is.EqualTo(TimeSpan.FromSeconds(4)));
        });
    }

    /// <summary>
    /// Asking a program to end and then killing it takes no longer than a photo at its worst, even with the shortest
    /// time a setting may give one, so whatever has room for a photo has room for an ending.
    /// </summary>
    [Test]
    public void AnEndingAtItsWorst_TakesNoLongerThanAPhotoAtItsWorst() =>
        Assert.That(Limits.AskBound + Limits.ReapBound,
            Is.LessThanOrEqualTo(Limits.LongestCapture(Limits.TimeoutMargin)));

    /// <summary>
    /// A capture allowed 7 s may hold its caller for 9, and the first one since the program started for 14, since it
    /// may wait for an older camera program first.
    /// </summary>
    [Test]
    public void TheFirstCapture_MayTakeTheWaitForAnOlderProgramToo()
    {
        var timeout = TimeSpan.FromSeconds(7);

        Assert.Multiple(() =>
        {
            Assert.That(Limits.LongestCapture(timeout), Is.EqualTo(TimeSpan.FromSeconds(9)));
            Assert.That(Limits.LongestFirstCapture(timeout), Is.EqualTo(TimeSpan.FromSeconds(14)));
        });
    }

    /// <summary>Limits that don't hold together are refused, naming the one at fault.</summary>
    [TestCase(nameof(RpicamLimits.JpegCeilingBytes), 0)]
    [TestCase(nameof(RpicamLimits.SmallestJpegBytes), 1)]
    [TestCase(nameof(RpicamLimits.StderrKeptBytes), 2)]
    [TestCase(nameof(RpicamLimits.ReapBound), 3)]
    [TestCase(nameof(RpicamLimits.LargestWidth), 4)]
    [TestCase(nameof(RpicamLimits.LargestHeight), 5)]
    [TestCase(nameof(RpicamLimits.SmallestJpegCapBytes), 6)]
    [TestCase(nameof(RpicamLimits.TimeoutMargin), 7)]
    [TestCase(nameof(RpicamLimits.LongestTimeout), 8)]
    [TestCase(nameof(RpicamLimits.LongestSettle), 9)]
    [TestCase(nameof(RpicamLimits.NearestLensDioptres), 10)]
    [TestCase(nameof(RpicamLimits.LeftoverWait), 11)]
    [TestCase(nameof(RpicamLimits.ShortestSettle), 12)]
    [TestCase(nameof(RpicamLimits.ShortestSettle), 13)]
    [TestCase(nameof(RpicamLimits.AskBound), 14)]
    public void LimitsThatDoNotHoldTogether_AreRefused_NamingTheOneAtFault(string named, int broken)
    {
        // Each case breaks one limit against the provisional rest: a ceiling under the smallest cap, a smallest cap
        // no bigger than the smallest still, a settle that leaves no margin within the longest time, a shortest settle
        // longer than the longest, and each other at zero.
        Assert.That(() => Make(broken),
            Throws.TypeOf<ArgumentOutOfRangeException>().With.Property(nameof(ArgumentException.ParamName))
                .EqualTo(char.ToLowerInvariant(named[0]) + named[1..]));
    }

    /// <summary>The provisional limits, as made through the constructor, hold together.</summary>
    [Test]
    public void TheProvisionalLimits_HoldTogether() => Assert.That(() => Make(broken: -1), Throws.Nothing);

    /// <summary>The default settings are inside the limits.</summary>
    [Test]
    public void TheDefaultSettings_AreInside() => Assert.That(Limits.FindSettingOutside(new StillSettings()), Is.Null);

    /// <summary>A setting just outside its range is named, and the same setting at its range's edge isn't.</summary>
    [TestCaseSource(nameof(SettingsAtTheirEdges))]
    public void ASettingJustOutsideItsRange_IsNamed_AndOneAtItsEdgeIsNot(StillSettings outside, StillSettings edge,
        string named)
    {
        Assert.Multiple(() =>
        {
            Assert.That(Limits.FindSettingOutside(outside), Is.EqualTo(named));
            Assert.That(Limits.FindSettingOutside(edge), Is.Null);
        });
    }

    /// <summary>
    /// No setting brings the kill into a healthy photo, of which the slowest measured took 4.1 s with a settle of 1 s:
    /// a photo gets 4 s beyond its settle, one with the shortest settle too, and beyond its search for focus.
    /// </summary>
    [TestCase(1000, 5000)]
    [TestCase(500, 4500)]
    public void APhotosTime_IsAtLeastFourSecondsBeyondItsSettle(int settleMilliseconds, int shortestMilliseconds)
    {
        var at = new StillSettings { Settle = TimeSpan.FromMilliseconds(settleMilliseconds) };
        var allowed = TimeSpan.FromMilliseconds(shortestMilliseconds);
        var tooShort = allowed - TimeSpan.FromTicks(1);

        Assert.Multiple(() =>
        {
            Assert.That(Limits.FindSettingOutside(at with { WarmTimeout = tooShort }), Is.EqualTo("WarmTimeout"));
            Assert.That(Limits.FindSettingOutside(at with { WarmTimeout = allowed }), Is.Null);
            Assert.That(Limits.FindSettingOutside(at with { ColdTimeout = tooShort }), Is.EqualTo("ColdTimeout"));
            Assert.That(Limits.FindSettingOutside(at with { ColdTimeout = allowed }), Is.Null);
        });
    }

    /// <summary>
    /// A photo that searches 3 s for focus gets at least 7 s, which are the ones it has unless a setting says more.
    /// </summary>
    [Test]
    public void AFocusPhotosTime_IsAtLeastFourSecondsBeyondItsSearch()
    {
        var at = new StillSettings { FocusSettle = TimeSpan.FromSeconds(3) };
        var allowed = TimeSpan.FromSeconds(7);

        Assert.Multiple(() =>
        {
            Assert.That(Limits.FindSettingOutside(at with { FocusTimeout = allowed - TimeSpan.FromTicks(1) }),
                Is.EqualTo("FocusTimeout"));
            Assert.That(Limits.FindSettingOutside(at with { FocusTimeout = allowed }), Is.Null);
        });
    }

    /// <summary>The adapter isn't made with a working cap past the ceiling, and names the setting it refused.</summary>
    [Test]
    public void TheAdapter_RefusesAWorkingCapPastTheCeiling_NamingIt()
    {
        var settings = new StillSettings { JpegCapBytes = Limits.JpegCeilingBytes + 1 };

        Assert.That(() => new RpicamCameraHardware(settings, Limits, new FakeTimeProvider()),
            Throws.TypeOf<ArgumentOutOfRangeException>().With.Property(nameof(ArgumentException.ParamName))
                .EqualTo(nameof(StillSettings.JpegCapBytes)));
    }

    /// <summary>Only bytes as long as the smallest still, starting FF D8 and ending FF D9, are a whole still.</summary>
    [Test]
    public void OnlyALongEnoughMarkedStill_IsWhole()
    {
        byte[] whole = [0xFF, 0xD8, .. new byte[Limits.SmallestJpegBytes - 4], 0xFF, 0xD9];
        byte[] short1 = [0xFF, 0xD8, .. new byte[Limits.SmallestJpegBytes - 5], 0xFF, 0xD9];
        byte[] noStart = [0xFF, 0xD7, .. new byte[Limits.SmallestJpegBytes - 4], 0xFF, 0xD9];
        byte[] noEnd = [0xFF, 0xD8, .. new byte[Limits.SmallestJpegBytes - 4], 0xFF, 0xD8];

        Assert.Multiple(() =>
        {
            Assert.That(Limits.IsWholeJpeg(whole), Is.True);
            Assert.That(Limits.IsWholeJpeg(short1), Is.False);
            Assert.That(Limits.IsWholeJpeg(noStart), Is.False);
            Assert.That(Limits.IsWholeJpeg(noEnd), Is.False);
            Assert.That(Limits.IsWholeJpeg([]), Is.False);
        });
    }

    /// <summary>Each setting just outside its range, beside the same setting at the edge, with its name.</summary>
    private static IEnumerable<TestCaseData> SettingsAtTheirEdges()
    {
        var at = new StillSettings();
        var settled = at.Settle + Limits.TimeoutMargin;

        // The utility refuses an odd side, so such a camera would never give a photo.
        yield return Edge(at with { Width = 2303 }, at with { Width = 2302 }, nameof(StillSettings.Width));
        yield return Edge(at with { Height = 1297 }, at with { Height = 1298 }, nameof(StillSettings.Height));
        yield return Edge(at with { Width = 0 }, at with { Width = 2 }, nameof(StillSettings.Width));
        yield return Edge(at with { Width = Limits.LargestWidth + 1 }, at with { Width = Limits.LargestWidth },
            nameof(StillSettings.Width));
        yield return Edge(at with { Height = 0 }, at with { Height = 2 }, nameof(StillSettings.Height));
        yield return Edge(at with { Height = Limits.LargestHeight + 1 }, at with { Height = Limits.LargestHeight },
            nameof(StillSettings.Height));
        yield return Edge(at with { Quality = 0 }, at with { Quality = 1 }, nameof(StillSettings.Quality));
        yield return Edge(at with { Quality = 101 }, at with { Quality = 100 }, nameof(StillSettings.Quality));
        yield return Edge(at with { JpegCapBytes = Limits.JpegCeilingBytes + 1 },
            at with { JpegCapBytes = Limits.JpegCeilingBytes }, nameof(StillSettings.JpegCapBytes));
        yield return Edge(at with { JpegCapBytes = Limits.SmallestJpegCapBytes - 1 },
            at with { JpegCapBytes = Limits.SmallestJpegCapBytes }, nameof(StillSettings.JpegCapBytes));
        // Written as digits: a shortest settle of 1 ms would pass a case that works them out from the limit. A settle
        // of zero would take the picture while the lens may still move.
        yield return Edge(at with { Settle = TimeSpan.FromMilliseconds(499) },
            at with { Settle = TimeSpan.FromMilliseconds(500) }, nameof(StillSettings.Settle));
        yield return Edge(at with { Settle = TimeSpan.Zero }, at with { Settle = TimeSpan.FromMilliseconds(500) },
            nameof(StillSettings.Settle));
        yield return Edge(at with { Settle = Limits.LongestSettle + TimeSpan.FromMilliseconds(1) },
            at with
            {
                Settle = Limits.LongestSettle,
                WarmTimeout = Limits.LongestTimeout,
                ColdTimeout = Limits.LongestTimeout
            },
            nameof(StillSettings.Settle));
        yield return Edge(at with { Settle = TimeSpan.FromMilliseconds(500.5) },
            at with { Settle = TimeSpan.FromMilliseconds(501) }, nameof(StillSettings.Settle));
        yield return Edge(at with { WarmTimeout = settled - TimeSpan.FromTicks(1) }, at with { WarmTimeout = settled },
            nameof(StillSettings.WarmTimeout));
        yield return Edge(at with { WarmTimeout = Limits.LongestTimeout + TimeSpan.FromTicks(1) },
            at with { WarmTimeout = Limits.LongestTimeout }, nameof(StillSettings.WarmTimeout));
        yield return Edge(at with { ColdTimeout = settled - TimeSpan.FromTicks(1) }, at with { ColdTimeout = settled },
            nameof(StillSettings.ColdTimeout));
        yield return Edge(at with { ColdTimeout = Limits.LongestTimeout + TimeSpan.FromTicks(1) },
            at with { ColdTimeout = Limits.LongestTimeout }, nameof(StillSettings.ColdTimeout));
        yield return Edge(at with { LensDioptres = -0.01 }, at with { LensDioptres = 0 },
            nameof(StillSettings.LensDioptres));
        yield return Edge(at with { LensDioptres = Limits.NearestLensDioptres + 0.01 },
            at with { LensDioptres = Limits.NearestLensDioptres }, nameof(StillSettings.LensDioptres));
        yield return Edge(at with { LensDioptres = double.NaN }, at with { LensDioptres = null },
            nameof(StillSettings.LensDioptres));

        // A search has the same shortest time.
        var searched = at.FocusSettle + Limits.TimeoutMargin;
        yield return Edge(at with { FocusSettle = TimeSpan.FromMilliseconds(499) },
            at with { FocusSettle = TimeSpan.FromMilliseconds(500) }, nameof(StillSettings.FocusSettle));
        yield return Edge(at with { FocusSettle = Limits.LongestSettle + TimeSpan.FromMilliseconds(1) },
            at with { FocusSettle = Limits.LongestSettle }, nameof(StillSettings.FocusSettle));
        yield return Edge(at with { FocusSettle = TimeSpan.FromMilliseconds(500.5) },
            at with { FocusSettle = TimeSpan.FromMilliseconds(501) }, nameof(StillSettings.FocusSettle));
        yield return Edge(at with { FocusTimeout = searched - TimeSpan.FromTicks(1) },
            at with { FocusTimeout = searched }, nameof(StillSettings.FocusTimeout));
        yield return Edge(at with { FocusTimeout = Limits.LongestTimeout + TimeSpan.FromTicks(1) },
            at with { FocusTimeout = Limits.LongestTimeout }, nameof(StillSettings.FocusTimeout));
    }

    /// <summary>One case: a setting outside, the same at its edge, and the name the first is refused by.</summary>
    private static TestCaseData Edge(StillSettings outside, StillSettings edge, string named) =>
        new(outside, edge, named);

    /// <summary>The provisional limits through the constructor, the one at this place broken, or none at -1.</summary>
    private static RpicamLimits Make(int broken)
    {
        var p = Limits;
        return new RpicamLimits(
            jpegCeilingBytes: broken == 0 ? p.SmallestJpegBytes : p.JpegCeilingBytes,
            smallestJpegBytes: broken == 1 ? 0 : p.SmallestJpegBytes,
            stderrKeptBytes: broken == 2 ? 0 : p.StderrKeptBytes,
            reapBound: broken == 3 ? TimeSpan.Zero : p.ReapBound,
            largestWidth: broken == 4 ? 0 : p.LargestWidth,
            largestHeight: broken == 5 ? 0 : p.LargestHeight,
            smallestJpegCapBytes: broken == 6 ? p.SmallestJpegBytes : p.SmallestJpegCapBytes,
            timeoutMargin: broken == 7 ? TimeSpan.Zero : p.TimeoutMargin,
            longestTimeout: broken == 8 ? TimeSpan.Zero : p.LongestTimeout,
            shortestSettle: broken switch
            {
                12 => TimeSpan.Zero,
                13 => p.LongestSettle + TimeSpan.FromMilliseconds(1),
                _ => p.ShortestSettle
            },
            longestSettle: broken == 9 ? p.LongestTimeout : p.LongestSettle,
            nearestLensDioptres: broken == 10 ? 0 : p.NearestLensDioptres,
            leftoverWait: broken == 11 ? TimeSpan.Zero : p.LeftoverWait,
            askBound: broken == 14 ? TimeSpan.Zero : p.AskBound);
    }
}
