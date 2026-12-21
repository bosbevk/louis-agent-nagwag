using Nagwag.Devices.Drivers.Presence.Radar.Reports;
using Nagwag.Devices.Emulators.Presence;

namespace Nagwag.Devices.Emulators.Tests.Presence;

/// <summary>
/// The pretend radar's frames read back by the driver's own reader as the report they were built from, and a garbled
/// one refused, so the pretend radar speaks the same wire as the real one.
/// </summary>
public sealed class PretendRadarFramesTests
{
    /// <summary>Each report, built into its frame, is read back whole, in order, and nothing is refused.</summary>
    [Test]
    public void AFrame_IsReadBackAsItsReport()
    {
        var someone = new RadarReport(RadarTargetState.MovingAndStill, 310, 64, 255, 87, 290);
        var nobody = new RadarReport(RadarTargetState.None, 0, 0, 0, 0, 0);
        var reader = new RadarFrameReader();

        var read = reader.Read([.. PretendRadarFrames.Of(someone), .. PretendRadarFrames.Of(nobody)]);

        Assert.That((read, reader.RefusedCount), Is.EqualTo((new[] { someone, nobody }, 0)));
    }

    /// <summary>The maker's own example of a basic report is the frame its report builds, byte for byte.</summary>
    [Test]
    public void TheMakersExample_IsTheFrameItsReportBuilds()
    {
        var stillAt81 = new RadarReport(RadarTargetState.Still, 81, 0, 0, 59, 0);

        Assert.That(PretendRadarFrames.Of(stillAt81),
            Is.EqualTo(new byte[]
            {
                0xF4, 0xF3, 0xF2, 0xF1, 0x0D, 0x00, 0x02, 0xAA, 0x02, 0x51, 0x00, 0x00, 0x00, 0x00, 0x3B, 0x00,
                0x00, 0x55, 0x00, 0xF8, 0xF7, 0xF6, 0xF5
            }));
    }

    /// <summary>A garbled frame is refused once for its check byte, and gives no report.</summary>
    [Test]
    public void AGarbledFrame_IsRefusedForItsCheck()
    {
        var someone = new RadarReport(RadarTargetState.Moving, 150, 60, 0, 0, 150);
        var reader = new RadarFrameReader();

        var read = reader.Read(PretendRadarFrames.Garbled(someone));

        Assert.That((read, reader.RefusedCount, reader.CountOf(FrameRefusal.WrongCheck)),
            Is.EqualTo((Array.Empty<RadarReport>(), 1, 1)));
    }
}
