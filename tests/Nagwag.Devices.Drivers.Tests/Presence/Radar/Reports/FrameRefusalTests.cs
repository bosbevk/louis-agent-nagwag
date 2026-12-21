using Nagwag.Devices.Drivers.Presence.Radar.Reports;
using static Nagwag.Devices.Drivers.Tests.Presence.Radar.Reports.ReportFrames;

namespace Nagwag.Devices.Drivers.Tests.Presence.Radar.Reports;

/// <summary>
/// A frame that breaks any of section 2.3.1's checks of Hi-Link's LD2410C serial protocol V1.07 gives no report,
/// is counted for its reason, and the reader finds the good frame after it.
/// </summary>
public sealed class FrameRefusalTests
{
    /// <summary>
    /// Each frame broken in one place is refused for that reason alone, and the good frame sent behind it in the same
    /// read is still reported: the length, the data's head (0xAA), its tail (0x55), its check byte (0x00) and the
    /// frame's tail (F8 F7 F6 F5), as section 2.3.1's tables give them.
    /// </summary>
    [TestCase(4, (byte)0x0E, FrameRefusal.WrongLength)]
    [TestCase(5, (byte)0x01, FrameRefusal.WrongLength)]
    [TestCase(7, (byte)0xAB, FrameRefusal.WrongInnerHead)]
    [TestCase(17, (byte)0x54, FrameRefusal.WrongInnerTail)]
    [TestCase(18, (byte)0x01, FrameRefusal.WrongCheck)]
    [TestCase(19, (byte)0xF9, FrameRefusal.WrongTail)]
    [TestCase(22, (byte)0xF4, FrameRefusal.WrongTail)]
    public void AFrameBrokenInOnePlace_IsRefusedForThatReason(int index, byte value, FrameRefusal reason)
    {
        var reader = new RadarFrameReader();
        var broken = With(Basic(state: 0x00, detection: 0), index, value);

        var reports = reader.Read(Joined(broken, Basic(state: 0x01, detection: 210)));

        Assert.Multiple(() =>
        {
            Assert.That(reports.Select(report => report.DetectionCentimetres), Is.EqualTo(new[] { 210 }));
            Assert.That(reader.CountOf(reason), Is.EqualTo(1));
            Assert.That(reader.RefusedCount, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// A target state section 2.3.2 doesn't define, such as 0x07, 0x08 or 0xFF, is never read as anything: the frame
    /// is refused.
    /// </summary>
    [TestCase((byte)0x07)]
    [TestCase((byte)0x08)]
    [TestCase((byte)0xFF)]
    public void AnUndefinedTargetState_IsRefused(byte state)
    {
        var reader = new RadarFrameReader();

        var reports = reader.Read(Joined(Basic(state: state), Basic()));

        Assert.Multiple(() =>
        {
            Assert.That(reports, Has.Count.EqualTo(1));
            Assert.That(reader.CountOf(FrameRefusal.UnknownTargetState), Is.EqualTo(1));
            Assert.That(reader.RefusedCount, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// The maker's engineering-mode example (section 2.3.2, data type 0x01) is refused as the wrong data type, its
    /// body skipped without counting again, and the basic frame after it is reported.
    /// </summary>
    [Test]
    public void AnEngineeringFrame_IsRefusedAsTheWrongDataType()
    {
        var reader = new RadarFrameReader();

        var reports = reader.Read(Joined(MakersEngineeringExample, Basic()));

        Assert.Multiple(() =>
        {
            Assert.That(reports, Has.Count.EqualTo(1));
            Assert.That(reader.CountOf(FrameRefusal.WrongDataType), Is.EqualTo(1));
            Assert.That(reader.RefusedCount, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// A length past anything the radar sends is refused at once, so the reader never waits for bytes that won't
    /// come: the frame behind it in the same read is reported.
    /// </summary>
    [Test]
    public void AHugeLength_IsRefusedAtOnce_WithoutWaitingForItsBytes()
    {
        var reader = new RadarFrameReader();
        byte[] start = [0xF4, 0xF3, 0xF2, 0xF1, 0xFF, 0xFF, 0x02];

        var reports = reader.Read(Joined(start, Basic()));

        Assert.Multiple(() =>
        {
            Assert.That(reports, Has.Count.EqualTo(1));
            Assert.That(reader.CountOf(FrameRefusal.WrongLength), Is.EqualTo(1));
        });
    }

    /// <summary>
    /// A frame cut short, its last bytes lost, is refused as a whole once its length is in, and the next frame,
    /// whose header fell inside it, is still reported.
    /// </summary>
    [Test]
    public void AFrameCutShort_IsRefused_AndTheNextFrameIsReported()
    {
        var reader = new RadarFrameReader();

        var reports = reader.Read(Joined(Basic(state: 0x00, detection: 0)[..12], Basic(state: 0x02, detection: 333)));

        Assert.Multiple(() =>
        {
            Assert.That(reports.Select(report => report.DetectionCentimetres), Is.EqualTo(new[] { 333 }));
            Assert.That(reader.RefusedCount, Is.EqualTo(1));
            Assert.That(reader.CountOf(FrameRefusal.OutOfSync), Is.Zero);
        });
    }

    /// <summary>A frame cut short with nothing after it yet waits for more bytes, refusing nothing.</summary>
    [Test]
    public void AFrameNotYetWhole_WaitsAndRefusesNothing()
    {
        var reader = new RadarFrameReader();

        var reports = reader.Read(Basic()[..12]);

        Assert.Multiple(() =>
        {
            Assert.That(reports, Is.Empty);
            Assert.That(reader.RefusedCount, Is.Zero);
        });
    }

    /// <summary>
    /// The counts add up over many frames: two broken ones among good ones are two refusals, each under its reason,
    /// and every good one is reported.
    /// </summary>
    [Test]
    public void TheCounts_AddUpOverAStream()
    {
        var reader = new RadarFrameReader();
        var noHead = With(Basic(), 7, 0x00);
        var noCheck = With(Basic(), 18, 0xFF);

        var reports = new List<RadarReport>();
        reports.AddRange(reader.Read(Joined(Basic(), noHead, Basic())));
        reports.AddRange(reader.Read(Joined(noCheck, Basic(), Basic())));

        Assert.Multiple(() =>
        {
            Assert.That(reports, Has.Count.EqualTo(4));
            Assert.That(reader.CountOf(FrameRefusal.WrongInnerHead), Is.EqualTo(1));
            Assert.That(reader.CountOf(FrameRefusal.WrongCheck), Is.EqualTo(1));
            Assert.That(reader.RefusedCount, Is.EqualTo(2));
        });
    }
}
