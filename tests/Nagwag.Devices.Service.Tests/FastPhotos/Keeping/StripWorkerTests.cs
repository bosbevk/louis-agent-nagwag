using Nagwag.Devices.Service.FastPhotos.Keeping;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Frames.Strip;

namespace Nagwag.Devices.Service.Tests.FastPhotos.Keeping;

/// <summary>The one worker that draws the strips under a watch's photos, beside every other photo's strip.</summary>
public sealed class StripWorkerTests
{
    /// <summary>
    /// Another photo has the turn, so the worker waits its pause and tries again. The watch's photo comes with its
    /// strip, and the log says how long that took and how many were lost.
    /// </summary>
    [Test]
    public async Task WhileAnotherPhotoHasTheTurn_ItPauses_AndThenDraws()
    {
        using var hold = new ManualResetEventSlim();
        var isHeld = false;
        var painter = new StandInPainter(_ =>
        {
            if (Volatile.Read(ref isHeld)) hold.Wait(FrameStripRig.Hold);
            return FrameStripRig.Painted;
        });
        using var rig = new WatchedRig(painter: painter);
        await rig.Worker.StartAsync(CancellationToken.None);
        rig.Signal.Open();
        await ControllerRig.UntilAsync(() => painter.Calls >= 2, "the warm-up");

        Volatile.Write(ref isHeld, true);
        var other = rig.Strip.PutOnAsync(FrameStripRig.Photo(), rig.Strip.NoteCall(), CancellationToken.None);
        await ControllerRig.UntilAsync(() => painter.LastWords is { TakenAt: ['2', ..] }, "the other photo's turn");
        var calls = painter.Calls;
        rig.Held.Begin(rig.In(10));
        rig.Held.Keep(rig.Photo());
        Volatile.Write(ref isHeld, false);
        hold.Set();
        await other;
        await ControllerRig.UntilAsync(() =>
        {
            rig.Clock.Advance(StripWorker.PauseWhileBusy);
            return rig.Kept.Pictures.ReadAfter(null, 4).Pictures.Count == 1;
        }, "the watch's photo");

        Assert.That(painter.Calls, Is.EqualTo(calls + 1));
        await ControllerRig.UntilAsync(() => rig.WorkerLog.Lines.Count == 1, "the line in the log");
        Assert.That(rig.WorkerLog.Lines.Single().Text.ReplaceLineEndings(" "),
            Does.EndWith("ms. Since the start 1 of them got one, and 0 were lost for want of one."));
        await rig.Worker.StopAsync(CancellationToken.None);
    }

    /// <summary>
    /// A caller's single photo comes while the worker draws and has more to do. It waits for the drawing under way,
    /// goes before the watch's next photo, and has its strip.
    /// </summary>
    [Test]
    public async Task ACallersPhoto_GoesBeforeTheWatchsNext()
    {
        using var hold = new ManualResetEventSlim();
        StandInPainter painter = null!;
        List<string> years = [];
        painter = new StandInPainter(_ =>
        {
            years.Add(painter.LastWords!.TakenAt[..4]);
            hold.Wait(FrameStripRig.Hold);
            return FrameStripRig.Painted;
        });
        using var rig = new WatchedRig(painter: painter);
        rig.Kept.AddUndrawn();
        rig.Kept.AddUndrawn();
        rig.Worker.Wake();
        await rig.Worker.StartAsync(CancellationToken.None);
        rig.Signal.Open();
        await ControllerRig.UntilAsync(() => painter.Calls == 1, "the worker's drawing");

        var callers = rig.Strip.PutOnAsync(FrameStripRig.Photo(), rig.Strip.NoteCall(), CancellationToken.None);
        hold.Set();

        Assert.That((await callers).HasStrip, Is.True);
        await ControllerRig.UntilAsync(() =>
        {
            rig.Clock.Advance(StripWorker.PauseWhileBusy);
            return painter.Calls == 3;
        }, "the watch's next photo");
        await rig.Worker.StopAsync(CancellationToken.None);
        Assert.That(years, Is.EqualTo(new[] { "2000", "2026", "2000" }));
    }
}
