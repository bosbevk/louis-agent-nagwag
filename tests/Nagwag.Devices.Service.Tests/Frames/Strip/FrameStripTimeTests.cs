using Nagwag.Devices.Service.Frames.Strip;

namespace Nagwag.Devices.Service.Tests.Frames.Strip;

/// <summary>
/// A strip gets only what is left of its call's time. However late a photo is, the strip never makes it later than the
/// ten seconds after which no drawing goes on, and the photo itself always comes.
/// </summary>
public sealed class FrameStripTimeTests
{
    /// <summary>
    /// A drawing may go on for its two seconds, or until the call is ten seconds old, whichever comes first. The time
    /// left never gets under three quarters of a second.
    /// </summary>
    [TestCase(0, 2000)]
    [TestCase(8000, 2000)]
    [TestCase(8001, 1999)]
    [TestCase(9250, 750)]
    public async Task ADrawing_IsStoppedWhenItsCallsTimeIsUp(int photoTook, int drawingMayTake)
    {
        var rig = new FrameStripRig(token =>
        {
            token.WaitHandle.WaitOne(FrameStripRig.Hold);
            return FrameStripRig.Painted;
        });
        var calledAt = rig.Strip.NoteCall();
        rig.Clock.Advance(TimeSpan.FromMilliseconds(photoTook));
        var photo = FrameStripRig.Photo();

        var given = await rig.RunOutOfTimeAsync(
            rig.PutOnAsync(photo, calledAt: calledAt), TimeSpan.FromMilliseconds(drawingMayTake));

        await rig.Painter.WaitUntilEndedAsync();
        Assert.That(given, Is.EqualTo(new FrameWithStrip(photo, 0, 0)));
    }

    /// <summary>
    /// With less than three quarters of a second left nothing is drawn. The photo comes at once, just as it was, the
    /// log says why once, and the next photo has its strip.
    /// </summary>
    [TestCase(9251)]
    [TestCase(10_000)]
    [TestCase(60_000)]
    public async Task APhotoThatIsTooLate_ComesAtOnceWithoutAStrip(int photoTook)
    {
        var rig = new FrameStripRig(_ => FrameStripRig.Painted);
        var calledAt = rig.Strip.NoteCall();
        rig.Clock.Advance(TimeSpan.FromMilliseconds(photoTook));
        var photo = FrameStripRig.Photo();

        FrameWithStrip[] given =
            [await rig.PutOnAsync(photo, calledAt: calledAt), await rig.PutOnAsync(photo, calledAt: calledAt)];
        var drawn = rig.Painter.Calls;
        var next = await rig.PutOnAsync(FrameStripRig.Photo());

        Assert.Multiple(() =>
        {
            Assert.That(given, Is.All.EqualTo(new FrameWithStrip(photo, 0, 0)));
            Assert.That(drawn, Is.Zero);
            Assert.That(next.HasStrip, Is.True);
            Assert.That(rig.Log.Lines.Select(told => told.Text), Is.EqualTo(new[]
            {
                "A photo came without its strip: the photo itself took too long to leave time for one.",
                "Photos have their strip again."
            }));
        });
    }
}
