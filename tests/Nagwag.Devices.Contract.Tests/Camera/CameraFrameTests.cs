using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;

namespace Nagwag.Devices.Contract.Tests.Camera;

/// <summary>
/// A picture is never empty, and once taken it is its own: the driver may reuse its buffer straight away, and the
/// picture kept is still the one that was taken.
/// </summary>
public class CameraFrameTests
{
    /// <summary>When the test's pictures are taken: a fixed moment, so nothing hangs on the clock.</summary>
    private static readonly DateTimeOffset Taken = new(2026, 12, 6, 21, 30, 0, TimeSpan.Zero);

    /// <summary>A picture made of no bytes can't be made, and says the picture is what's wrong.</summary>
    [Test]
    public void AFrameOfNoBytes_IsRefused()
    {
        var refusal = Assert.Throws<ArgumentOutOfRangeException>(
            () => _ = new CameraFrame([], Taken, PictureReading.NotSaid));

        Assert.That(refusal.ParamName, Is.EqualTo(nameof(CameraFrame.Jpeg)));
    }

    /// <summary>
    /// A driver that writes its next picture into the same buffer leaves the frame it already gave as it was.
    /// </summary>
    [Test]
    public void AFrame_KeepsItsOwnCopy_WhenTheDriversBufferChanges()
    {
        byte[] buffer = [0xFF, 0xD8, 0xFF, 0xD9];
        var frame = new CameraFrame(buffer, Taken, PictureReading.NotSaid);

        buffer[1] = 0x00;

        Assert.Multiple(() =>
        {
            Assert.That(frame.Jpeg.ToArray(), Is.EqualTo(new byte[] { 0xFF, 0xD8, 0xFF, 0xD9 }));
            Assert.That(frame.TakenAtUtc, Is.EqualTo(Taken));
        });
    }

    /// <summary>A copy with other bytes is still the same photo: its time and the camera's reading stay.</summary>
    [Test]
    public void ACopyWithOtherBytes_KeepsItsTimeAndReading()
    {
        var reading = new PictureReading(2.6, FocusResult.Found, 9672);
        var frame = new CameraFrame([0xFF, 0xD8, 0xFF, 0xD9], Taken, reading) { IsLightUnsettled = true };

        var copy = frame.CopyWithJpeg([0xFF, 0xD8, 7, 0xFF, 0xD9]);

        Assert.That((copy.Jpeg.Length, copy.TakenAtUtc, copy.Reading), Is.EqualTo((5, Taken, reading)));
        Assert.That(copy.IsLightUnsettled, Is.True);
    }

    /// <summary>The picture's bytes are handed out only to be read: no public member gives out an array.</summary>
    [Test]
    public void AFrame_HandsItsBytesOutOnlyAsReadOnlyMemory()
    {
        var jpeg = typeof(CameraFrame).GetProperty(nameof(CameraFrame.Jpeg));
        var arrays = typeof(CameraFrame).GetProperties().Where(property => property.PropertyType == typeof(byte[]));

        Assert.Multiple(() =>
        {
            Assert.That(jpeg?.PropertyType, Is.EqualTo(typeof(ReadOnlyMemory<byte>)));
            Assert.That(arrays, Is.Empty);
        });
    }
}
