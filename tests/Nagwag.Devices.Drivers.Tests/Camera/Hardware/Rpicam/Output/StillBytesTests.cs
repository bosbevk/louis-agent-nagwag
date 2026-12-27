using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Output;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Output;

/// <summary>
/// A program that hangs with its output open is read until its time is over, and what it wrote before then isn't lost:
/// how warm the camera was may stand in it.
/// </summary>
public sealed class StillBytesTests
{
    /// <summary>Two pieces are written, the pipe stays open, and the time runs out.</summary>
    [Test]
    public async Task AReadingWhoseTimeRunsOut_GivesWhatCameSoFar()
    {
        List<FakeStillChild> started = [];
        FakeStillChild.StartingInto(started)([]);
        using var time = new CancellationTokenSource();
        started[0].WriteOutput([1, 2]);
        started[0].WriteOutput([3]);

        var reading = StillBytes.ReadAsync(started[0].Output, capBytes: 1024, time.Token);
        await time.CancelAsync();

        Assert.That(await FakeStillChild.OutcomeOfAsync(reading), Is.Null, "the reading failed");
        Assert.That(await reading, Is.EqualTo(new byte[] { 1, 2, 3 }));
    }
}
