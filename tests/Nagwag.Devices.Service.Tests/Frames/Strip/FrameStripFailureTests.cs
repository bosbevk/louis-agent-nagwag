using Nagwag.Devices.Service.Frames.Strip;
using Nagwag.Devices.Service.Frames.Strip.Jpeg;
using Nagwag.Devices.Service.Tests.Health.Fakes;

namespace Nagwag.Devices.Service.Tests.Frames.Strip;

/// <summary>
/// A strip that can't be drawn costs the photo nothing: it comes as it was, the next one has its strip, and the log
/// says why once, with nothing of the picture.
/// </summary>
public sealed class FrameStripFailureTests
{
    private const int MostPhotoBytes = 3 * 1024 * 1024;
    private const int MostMoreBytes = 128 * 1024;
    private const string Secret = "taken at 12:35";

    /// <summary>Each way a painter can fail, by name, with the line the log then holds.</summary>
    private static IEnumerable<TestCaseData> Failures()
    {
        const string failed = "A photo came without its strip: the drawing failed with ";
        yield return Failure("throws", () => throw new InvalidOperationException(Secret),
            $"{failed}InvalidOperationException.");
        yield return Failure("has no memory", () => throw new OutOfMemoryException(), $"{failed}OutOfMemoryException.");
        yield return Failure("stops by itself", () => throw new OperationCanceledException(),
            $"{failed}OperationCanceledException.");
        yield return Failure("times out by itself", () => throw new TimeoutException(), $"{failed}TimeoutException.");
        yield return Failure("gives no bytes", () => new PaintedStrip(default, 61, 1296),
            $"{failed}ArgumentOutOfRangeException.");
        yield return Failure("gives no rows", () => FrameStripRig.Painted with { StripRows = 0 },
            $"{failed}ArgumentOutOfRangeException.");
        yield return Failure("doesn't know the photo", () => throw new UnknownPhotoException(),
            "A photo came without its strip: it isn't of the kind a strip can be joined to.");
        yield return Failure("gives too much",
            () => FrameStripRig.Painted with { Jpeg = new byte[MostMoreBytes + 6] },
            "A photo came without its strip: the strip made the picture larger than it may be.");
    }

    /// <summary>The photo comes as it was, the log says why, and the next photo has its strip.</summary>
    [TestCaseSource(nameof(Failures))]
    public async Task APainterThatFails_LeavesThePhotoAsItWas(Func<PaintedStrip> fail, string line)
    {
        var fails = true;
        var rig = new FrameStripRig(_ => fails ? fail() : FrameStripRig.Painted);
        var photo = FrameStripRig.Photo();

        var given = await rig.PutOnAsync(photo);
        fails = false;
        var next = await rig.PutOnAsync(FrameStripRig.Photo());

        Assert.Multiple(() =>
        {
            Assert.That(given, Is.EqualTo(new FrameWithStrip(photo, 0, 0)));
            Assert.That(next.HasStrip, Is.True, "the turn wasn't given back");
            Assert.That(rig.Log.Lines.Select(told => told.Text),
                Is.EqualTo(new[] { line, "Photos have their strip again." }));
        });
    }

    /// <summary>Words that can't be made are one more reason for no strip.</summary>
    [Test]
    public async Task WordsThatCannotBeMade_LeaveThePhotoAsItWas()
    {
        var rig = new FrameStripRig(_ => FrameStripRig.Painted, words: _ => throw new TimeZoneNotFoundException());
        var photo = FrameStripRig.Photo();

        Assert.That(await rig.PutOnAsync(photo), Is.EqualTo(new FrameWithStrip(photo, 0, 0)));
    }

    /// <summary>A computer that can give no thread leaves the photo as it was, and the turn is free again.</summary>
    [Test]
    public async Task AThreadThatCannotStart_LeavesThePhotoAsItWas()
    {
        var rig = new FrameStripRig(_ => FrameStripRig.Painted, scheduler: new FirstStartFails());
        var photo = FrameStripRig.Photo();

        Assert.That(await rig.PutOnAsync(photo), Is.EqualTo(new FrameWithStrip(photo, 0, 0)));
        Assert.That((await rig.PutOnAsync(FrameStripRig.Photo())).HasStrip, Is.True);
    }

    /// <summary>
    /// A wait that can't be timed costs the strip alone: the photo comes as it was, its drawing is told to stop, the
    /// log says why, and a later photo has its strip.
    /// </summary>
    [Test]
    public async Task ATimerThatCannotBeMade_LeavesThePhotoAsItWas()
    {
        var first = true;
        var rig = new FrameStripRig(stop =>
        {
            // Holds the first drawing until it is told to stop, since one that has ended needs no timer.
            if (first)
                stop.WaitHandle.WaitOne(FrameStripRig.Hold);
            first = false;
            return FrameStripRig.Painted;
        }, clock: new FirstTimerFails());
        var photo = FrameStripRig.Photo();

        Assert.That(await rig.PutOnAsync(photo), Is.EqualTo(new FrameWithStrip(photo, 0, 0)));
        await rig.UntilOneHasItsStripAsync();
        Assert.That(rig.Log.Lines.Select(told => told.Text), Is.EqualTo(new[]
        {
            "A photo came without its strip: the drawing failed with OutOfMemoryException.",
            "Photos have their strip again."
        }));
    }

    /// <summary>A photo of 3 MiB is drawn, with 128 KiB more, and one byte past 3 MiB is never handed over.</summary>
    [Test]
    public async Task APhotoPastTheLimit_IsNeverPainted()
    {
        var largest = FrameStripRig.Painted with { Jpeg = new byte[MostPhotoBytes + MostMoreBytes] };
        var rig = new FrameStripRig(_ => largest);
        var tooLarge = FrameStripRig.Photo(MostPhotoBytes + 1);

        var without = await rig.PutOnAsync(tooLarge);
        Assert.That(rig.Painter.Calls, Is.Zero);
        var with = await rig.PutOnAsync(FrameStripRig.Photo(MostPhotoBytes));

        Assert.Multiple(() =>
        {
            Assert.That(without, Is.EqualTo(new FrameWithStrip(tooLarge, 0, 0)));
            Assert.That(with.HasStrip, Is.True);
        });
    }

    /// <summary>One reason is told once however often it comes, and again only after a photo had its strip.</summary>
    [Test]
    public async Task OneReason_IsToldOnce()
    {
        var fails = true;
        var rig = new FrameStripRig(_ => fails ? throw new InvalidOperationException() : FrameStripRig.Painted);

        for (var photo = 0; photo < 10; photo++)
            await rig.PutOnAsync(FrameStripRig.Photo());
        await rig.PutOnAsync(FrameStripRig.Photo(MostPhotoBytes + 1));
        Assert.That(rig.Log.Lines, Has.Count.EqualTo(2));

        fails = false;
        await rig.PutOnAsync(FrameStripRig.Photo());
        await rig.PutOnAsync(FrameStripRig.Photo());
        Assert.That(rig.Log.Lines, Has.Count.EqualTo(3));

        fails = true;
        await rig.PutOnAsync(FrameStripRig.Photo());
        Assert.That(rig.Log.Lines, Has.Count.EqualTo(4));
    }

    /// <summary>A drawing that is late is told as late, and never a second time as failed once it stops.</summary>
    [Test]
    public async Task ALateDrawing_IsToldOnceAsLate()
    {
        var late = true;
        var rig = new FrameStripRig(token =>
        {
            if (late)
                token.WaitHandle.WaitOne(FrameStripRig.Hold);

            token.ThrowIfCancellationRequested();
            return FrameStripRig.Painted;
        });
        await rig.RunOutOfTimeAsync(rig.PutOnAsync(FrameStripRig.Photo()));
        late = false;
        await rig.UntilOneHasItsStripAsync();

        Assert.That(rig.Log.Lines.Select(told => told.Text), Is.EqualTo(new[]
        {
            "A photo came without its strip: the drawing took too long.", "Photos have their strip again."
        }));
    }

    /// <summary>A log that can't be written doesn't keep the photo back.</summary>
    [Test]
    public async Task ALogThatFails_LeavesThePhotoComing()
    {
        var log = new FailingLogger<FrameStrip>();
        var rig = new FrameStripRig(_ => throw new InvalidOperationException(), log: log);
        var photo = FrameStripRig.Photo();

        Assert.That(await rig.PutOnAsync(photo), Is.EqualTo(new FrameWithStrip(photo, 0, 0)));
        Assert.That(log.Tries, Is.EqualTo(1));
    }

    /// <summary>A failure as a case, named for what the painter does.</summary>
    private static TestCaseData Failure(string name, Func<PaintedStrip> fail, string line) =>
        new TestCaseData(fail, line).SetArgDisplayNames(name);

    /// <summary>The computer's own clock, out of memory the first time it is asked for a timer.</summary>
    private sealed class FirstTimerFails : TimeProvider
    {
        private bool _failed;

        /// <summary>Refuses the first, and makes the others.</summary>
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            if (_failed)
                return base.CreateTimer(callback, state, dueTime, period);

            _failed = true;
            throw new OutOfMemoryException();
        }
    }

    /// <summary>A computer out of threads the first time it is asked, and with one for each drawing after.</summary>
    private sealed class FirstStartFails : TaskScheduler
    {
        private bool _failed;

        /// <summary>Refuses the first, and runs the others on a thread of their own.</summary>
        protected override void QueueTask(Task task)
        {
            if (!_failed)
            {
                _failed = true;
                throw new OutOfMemoryException();
            }

            new Thread(() => TryExecuteTask(task)) { IsBackground = true }.Start();
        }

        /// <summary>Nothing runs on the thread that asks.</summary>
        protected override bool TryExecuteTaskInline(Task task, bool taskWasPreviouslyQueued) => false;

        /// <summary>None waits in line.</summary>
        protected override IEnumerable<Task> GetScheduledTasks() => [];
    }
}
