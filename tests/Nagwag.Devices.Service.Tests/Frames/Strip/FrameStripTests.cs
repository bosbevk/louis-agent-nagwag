using Nagwag.Devices.Service.Frames.Strip;

namespace Nagwag.Devices.Service.Tests.Frames.Strip;

/// <summary>
/// One strip is drawn at a time, and a photo never waits longer than two seconds for its own. Whatever the drawing
/// does, the photo comes.
/// </summary>
public sealed class FrameStripTests
{
    /// <summary>
    /// A drawing that takes too long is told to stop at two seconds, and its photo comes then, just as it was.
    /// </summary>
    [Test]
    public async Task ADrawingThatTakesTooLong_IsStoppedAndThePhotoComes()
    {
        var rig = new FrameStripRig(PaintUntilStopped);
        var photo = FrameStripRig.Photo();

        var given = await rig.RunOutOfTimeAsync(rig.PutOnAsync(photo));

        await rig.Painter.WaitUntilEndedAsync();
        AssertIsWithout(given, photo);
    }

    /// <summary>
    /// A painted photo is given out with the painter's bytes and rows, and keeps its own time and what the camera said
    /// of it. The words are made from the photo's time.
    /// </summary>
    [Test]
    public async Task APaintedPhoto_KeepsItsTimeAndReading()
    {
        var rig = new FrameStripRig(_ => FrameStripRig.Painted);
        var photo = FrameStripRig.Photo();
        rig.Clock.Advance(TimeSpan.FromMinutes(1));

        var given = await rig.PutOnAsync(photo);

        Assert.Multiple(() =>
        {
            Assert.That(given.Frame.Jpeg.ToArray(), Is.EqualTo(FrameStripRig.Painted.Jpeg.ToArray()));
            Assert.That((given.HasStrip, given.StripRows, given.PhotoRows), Is.EqualTo((true, 61, 1296)));
            Assert.That(given.Frame.TakenAtUtc, Is.EqualTo(photo.TakenAtUtc));
            Assert.That(given.Frame.Reading, Is.EqualTo(photo.Reading));
            Assert.That(rig.Painter.LastWords?.TakenAt, Is.EqualTo($"{photo.TakenAtUtc:O}"));
        });
    }

    /// <summary>
    /// While one strip is drawn, a photo nobody waits for comes at once without. A caller's waits, but no longer than
    /// leaves the time a drawing needs. The first gets its own.
    /// </summary>
    [Test]
    public async Task WhileOneIsDrawn_OnlyACallersPhotoWaits_AndNotForLong()
    {
        using var held = new ManualResetEventSlim();
        var rig = new FrameStripRig(token => PaintOnceLetGo(held, token));
        var first = rig.PutOnAsync(FrameStripRig.Photo());

        var second = FrameStripRig.Photo();
        var without = await rig.PutOnIfFreeAsync(second);
        var callers = await rig.RunOutOfTimeAsync(rig.PutOnAsync(second), TimeSpan.FromMilliseconds(1250));
        held.Set();

        AssertIsWithout(without, second, wasTurnTaken: true);
        AssertIsWithout(callers, second, wasTurnTaken: true);
        Assert.Multiple(async () =>
        {
            Assert.That((await first).HasStrip, Is.True);
            Assert.That(rig.Painter.Calls, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// A drawing that doesn't hear it must stop keeps the turn until it really ends, so none runs beside it. After
    /// that the next photo has its strip, whether the late one was painted or failed.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task ALateDrawing_KeepsTheTurnUntilItReallyEnds(bool fails)
    {
        using var held = new ManualResetEventSlim();
        var first = true;
        var rig = new FrameStripRig(_ =>
        {
            var failsNow = fails && first;
            first = false;
            held.Wait(FrameStripRig.Hold);
            return failsNow ? throw new InvalidOperationException() : FrameStripRig.Painted;
        });
        await rig.RunOutOfTimeAsync(rig.PutOnAsync(FrameStripRig.Photo()));

        var next = FrameStripRig.Photo();
        AssertIsWithout(await rig.PutOnIfFreeAsync(next), next, wasTurnTaken: true);
        Assert.That(rig.Painter.Calls, Is.EqualTo(1), "a second drawing ran beside the late one");

        held.Set();
        await rig.UntilOneHasItsStripAsync();
        Assert.That(rig.Painter.MostAtOnce, Is.EqualTo(1));
    }

    /// <summary>Of fifty photos at the same moment, never two are drawn at once, and every one comes.</summary>
    [Test]
    public async Task FiftyAtOnce_NeverDrawTwoTogether()
    {
        var rig = new FrameStripRig(_ =>
        {
            Thread.Sleep(5);
            return FrameStripRig.Painted;
        });
        using var start = new ManualResetEventSlim();
        var asking = Enumerable.Range(0, 50).Select(_ => Task.Run(() =>
        {
            start.Wait(FrameStripRig.Patience);
            return rig.PutOnAsync(FrameStripRig.Photo());
        })).ToArray();

        start.Set();
        var given = await Task.WhenAll(asking);

        Assert.Multiple(() =>
        {
            Assert.That(given.Count(photo => photo.HasStrip), Is.EqualTo(rig.Painter.Calls).And.Positive);
            Assert.That(rig.Painter.MostAtOnce, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// A caller who leaves gets their cancellation, never a photo. The drawing is told to stop, and the turn stays with
    /// it until it does.
    /// </summary>
    [Test]
    public async Task ACallerWhoLeaves_GetsTheirCancellation()
    {
        using var held = new ManualResetEventSlim();
        using var call = new CancellationTokenSource();
        var toldToStop = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var rig = new FrameStripRig(token =>
        {
            using var stop = token.Register(toldToStop.SetResult);
            return PaintOnceLetGo(held, CancellationToken.None);
        });
        var asked = rig.PutOnAsync(FrameStripRig.Photo(), call.Token);
        await rig.Painter.WaitUntilBegunAsync();

        await call.CancelAsync();

        Assert.That(async () => await asked, Throws.InstanceOf<OperationCanceledException>());
        await toldToStop.Task.WaitAsync(FrameStripRig.Patience);
        var next = await rig.PutOnIfFreeAsync(FrameStripRig.Photo());
        Assert.That(next.WasTurnTaken, Is.True, "the turn was given back early");

        held.Set();
        await rig.UntilOneHasItsStripAsync();
        Assert.That((rig.Painter.MostAtOnce, rig.Log.Lines.Count), Is.EqualTo((1, 0)));
    }

    /// <summary>A call that is over before it asks draws nothing, and the turn stays free.</summary>
    [Test]
    public async Task ACallAlreadyOver_DrawsNothing()
    {
        var rig = new FrameStripRig(_ => FrameStripRig.Painted);

        Assert.That(async () => await rig.PutOnAsync(FrameStripRig.Photo(), new CancellationToken(true)),
            Throws.InstanceOf<OperationCanceledException>());

        Assert.That(rig.Painter.Calls, Is.Zero);
        Assert.That((await rig.PutOnAsync(FrameStripRig.Photo())).HasStrip, Is.True);
    }

    /// <summary>
    /// The drawing has a thread of its own that keeps no program alive, and whoever waited for the photo doesn't go on
    /// there.
    /// </summary>
    [Test]
    public async Task ItDrawsOnAThreadOfItsOwn()
    {
        using var held = new ManualResetEventSlim();
        var rig = new FrameStripRig(token => PaintOnceLetGo(held, token));
        var goesOnInThePool = GoesOnInThePoolAsync(rig.Strip);
        await rig.Painter.WaitUntilBegunAsync();
        held.Set();

        Assert.Multiple(async () =>
        {
            Assert.That(await goesOnInThePool.WaitAsync(FrameStripRig.Patience), Is.True);
            Assert.That(rig.Painter.HadItsOwnThread, Is.True);
        });
    }

    /// <summary>Asks for a strip, and says whether the caller goes on in the pool once it comes.</summary>
    private static async Task<bool> GoesOnInThePoolAsync(FrameStrip strip)
    {
        await strip.PutOnAsync(FrameStripRig.Photo(), strip.NoteCall(), CancellationToken.None).ConfigureAwait(false);
        return Thread.CurrentThread.IsThreadPoolThread;
    }

    /// <summary>Paints nothing until it is told to stop.</summary>
    private static PaintedStrip PaintUntilStopped(CancellationToken token)
    {
        token.WaitHandle.WaitOne(FrameStripRig.Hold);
        token.ThrowIfCancellationRequested();
        return FrameStripRig.Painted;
    }

    /// <summary>Paints once the test lets it, or stops when it is told to.</summary>
    private static PaintedStrip PaintOnceLetGo(ManualResetEventSlim held, CancellationToken token)
    {
        held.Wait(FrameStripRig.Hold, token);
        return FrameStripRig.Painted;
    }

    /// <summary>
    /// The very photo that went in came out, and it says that it has no strip, and whether another photo had the turn.
    /// </summary>
    private static void AssertIsWithout(
        FrameWithStrip given, Contract.Camera.CameraFrame photo, bool wasTurnTaken = false)
    {
        var without = new FrameWithStrip(photo, 0, 0) { WasTurnTaken = wasTurnTaken };
        Assert.That(given, Is.EqualTo(without));
    }
}
