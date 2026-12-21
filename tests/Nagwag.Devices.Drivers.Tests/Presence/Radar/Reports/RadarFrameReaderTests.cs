using Nagwag.Devices.Drivers.Presence.Radar.Reports;
using static Nagwag.Devices.Drivers.Tests.Presence.Radar.Reports.ReportFrames;

namespace Nagwag.Devices.Drivers.Tests.Presence.Radar.Reports;

/// <summary>
/// The radar's report frames, read from bytes however they arrive, as Hi-Link's LD2410C serial protocol V1.07 lays
/// them out in section 2.3.
/// </summary>
public sealed class RadarFrameReaderTests
{
    /// <summary>The maker's basic example in section 2.3.2 reads as the maker explains it, refusing nothing.</summary>
    [Test]
    public void TheMakersExample_ReadsAsTheMakerExplainsIt()
    {
        var reader = new RadarFrameReader();

        var reports = reader.Read(MakersBasicExample);

        Assert.Multiple(() =>
        {
            Assert.That(reports, Is.EqualTo(new[] { new RadarReport(RadarTargetState.Still, 81, 0, 0, 59, 0) }));
            Assert.That(reader.RefusedCount, Is.Zero);
        });
    }

    /// <summary>A distance is two bytes, low byte first (section 2.3.2), so 600 cm is read whole, not as 88.</summary>
    [Test]
    public void ADistance_IsReadLowByteFirst()
    {
        var reader = new RadarFrameReader();

        var reports = reader.Read(Basic(state: 0x03, moving: 600, movingEnergy: 100, still: 345, stillEnergy: 42,
            detection: 520));

        Assert.That(reports,
            Is.EqualTo(new[] { new RadarReport(RadarTargetState.MovingAndStill, 600, 100, 345, 42, 520) }));
    }

    /// <summary>A frame cut at any point between two reads is still one report, and nothing is refused.</summary>
    [Test]
    public void AFrameSplitAtAnyPoint_IsOneReport()
    {
        var frame = Basic();

        for (var cut = 1; cut < frame.Length; cut++)
        {
            var reader = new RadarFrameReader();

            var first = reader.Read(frame.AsSpan(0, cut));
            var second = reader.Read(frame.AsSpan(cut));

            Assert.Multiple(() =>
            {
                Assert.That(first, Is.Empty, $"cut at {cut}");
                Assert.That(second, Has.Count.EqualTo(1), $"cut at {cut}");
                Assert.That(reader.RefusedCount, Is.Zero, $"cut at {cut}");
            });
        }
    }

    /// <summary>A frame sent one byte at a time is one report, once its last byte comes.</summary>
    [Test]
    public void AFrameOneByteAtATime_IsOneReport()
    {
        var reader = new RadarFrameReader();

        var reports = Basic().SelectMany(one => reader.Read([one])).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(reports, Has.Count.EqualTo(1));
            Assert.That(reader.RefusedCount, Is.Zero);
        });
    }

    /// <summary>Several frames in one read are each reported, in the order they came.</summary>
    [Test]
    public void SeveralFramesInOneRead_AreEachReported_InOrder()
    {
        var reader = new RadarFrameReader();

        var reports = reader.Read(Joined(Basic(state: 0x00, detection: 0), Basic(state: 0x01, detection: 120),
            Basic(state: 0x02, detection: 240)));

        Assert.That(reports.Select(report => report.DetectionCentimetres), Is.EqualTo(new[] { 0, 120, 240 }));
    }

    /// <summary>A reader that joins mid-frame skips to the next header, counting the bytes it skipped once.</summary>
    [Test]
    public void BytesBeforeAHeader_AreSkipped_AndCountedOnce()
    {
        var reader = new RadarFrameReader();

        var reports = reader.Read(Joined(MakersBasicExample[9..], Basic()));

        Assert.Multiple(() =>
        {
            Assert.That(reports, Has.Count.EqualTo(1));
            Assert.That(reader.CountOf(FrameRefusal.OutOfSync), Is.EqualTo(1));
            Assert.That(reader.RefusedCount, Is.EqualTo(1));
        });
    }

    /// <summary>Junk that runs on over several reads, and a header split across the last two, count once.</summary>
    [Test]
    public void JunkOverSeveralReads_AndAHeaderSplitAcrossThem_CountOnce()
    {
        var reader = new RadarFrameReader();
        var frame = Basic();

        var reports = new List<RadarReport>();
        reports.AddRange(reader.Read([0x00, 0x13, 0xF4]));
        reports.AddRange(reader.Read([0x37, 0xF4, 0xF3]));
        reports.AddRange(reader.Read(frame.AsSpan(2)));

        Assert.Multiple(() =>
        {
            Assert.That(reports, Has.Count.EqualTo(1));
            Assert.That(reader.CountOf(FrameRefusal.OutOfSync), Is.EqualTo(1));
        });
    }

    /// <summary>
    /// The four states of section 2.3.2's target-state table that watch the room are ok, nobody included, while
    /// the three of its noise detection, 0x04 to 0x06, are reported but not ok.
    /// </summary>
    [TestCase((byte)0x00, RadarTargetState.None, true)]
    [TestCase((byte)0x01, RadarTargetState.Moving, true)]
    [TestCase((byte)0x02, RadarTargetState.Still, true)]
    [TestCase((byte)0x03, RadarTargetState.MovingAndStill, true)]
    [TestCase((byte)0x04, RadarTargetState.NoiseDetecting, false)]
    [TestCase((byte)0x05, RadarTargetState.NoiseDetectionSucceeded, false)]
    [TestCase((byte)0x06, RadarTargetState.NoiseDetectionFailed, false)]
    public void EachTargetState_IsReported_OkOnlyWhileWatching(byte state, RadarTargetState expected, bool ok)
    {
        var reader = new RadarFrameReader();

        var reports = reader.Read(Basic(state: state));

        Assert.That(reports.Select(report => (report.TargetState, report.IsOk)), Is.EqualTo(new[] { (expected, ok) }));
    }
}
