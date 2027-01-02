using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Contract.Kept;
using Nagwag.Devices.Contract.Measuring;
using Nagwag.Devices.Service.Frames.Strip;
using Nagwag.Devices.Service.Kept;
using Nagwag.Devices.Service.Tests.Clocks;

namespace Nagwag.Devices.Service.Tests.Kept;

/// <summary>
/// The queue does one thing at a time: whatever is asked of it while a photo is taken in, or while its timer lets
/// photos go, waits until that is done.
/// </summary>
public class KeptLockTests
{
    private static readonly CameraFrame Frame = new(new byte[100], DateTimeOffset.UnixEpoch, PictureReading.NotSaid);
    private static readonly KeptNumber Number = new(StartName.New(), 1);

    /// <summary>Everything that can be asked of the queue beside a photo coming in.</summary>
    private static IEnumerable<TestCaseData> Calls()
    {
        yield return Call("Add", queue => queue.Add(Shot()));
        yield return Call("NoteMissing", queue => queue.NoteMissing(GapReason.Heat));
        yield return Call("TryTakeForStrip", queue => queue.TryTakeForStrip(out _, out _));
        yield return Call("FinishStrip", queue => queue.FinishStrip(Number, new FrameWithStrip(Frame, 60, 1296)));
        yield return Call("NoteStripFailed", queue => queue.NoteStripFailed(Number));
        yield return Call("ReadAfter", queue => queue.ReadAfter(null, 4));
        yield return Call("TotalBytes", queue => _ = queue.TotalBytes);
        yield return Call("Dispose", queue => queue.Dispose());
    }

    /// <summary>No call goes on in the middle of a photo being taken in.</summary>
    [TestCaseSource(nameof(Calls))]
    public void WhileAPhotoComesIn_EveryOtherCallWaits(Action<KeptPictures> call)
    {
        using var clock = new HeldClock();
        using var queue = new KeptPictures(KeptLimits.Default, clock);

        Assert.That(clock.MakesWait(() => queue.Add(Shot()), () => call(queue)), Is.True);
    }

    /// <summary>The timer waits for a photo that is being taken in.</summary>
    [Test]
    public void WhileAPhotoComesIn_TheTimerWaits()
    {
        using var clock = new HeldClock();
        using var queue = new KeptPictures(KeptLimits.Default, clock);

        Assert.That(clock.MakesWait(() => queue.Add(Shot()), clock.FireTimer), Is.True);
    }

    /// <summary>
    /// Closing the queue waits for a timer that is letting photos go, and a timer that comes after it changes nothing.
    /// </summary>
    [Test]
    public void ClosingTheQueue_WaitsForTheTimer()
    {
        using var clock = new HeldClock();
        using var queue = new KeptPictures(KeptLimits.Default, clock);
        queue.Add(Shot());

        var waited = clock.MakesWait(clock.FireTimer, queue.Dispose);

        Assert.Multiple(() =>
        {
            Assert.That(waited, Is.True);
            Assert.That(clock.FireTimer, Throws.Nothing);
            Assert.That(queue.TotalBytes, Is.Zero);
        });
    }

    /// <summary>One call by its name.</summary>
    private static TestCaseData Call(string name, Action<KeptPictures> call) =>
        new TestCaseData(call).SetArgDisplayNames(name);

    /// <summary>A small photo of no movement.</summary>
    private static KeptShot Shot() => new(Frame, Measurement.Of(40), null, true);
}
