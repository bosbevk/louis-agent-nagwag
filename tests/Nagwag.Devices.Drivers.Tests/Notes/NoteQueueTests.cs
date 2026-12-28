using System.Collections.Concurrent;
using Nagwag.Devices.Drivers.Notes;

namespace Nagwag.Devices.Drivers.Tests.Notes;

/// <summary>
/// The queue every driver's notes go through. That it has an end, keeps the order and never holds whoever hands a note
/// over is tested on the head's notes and the camera's.
/// </summary>
public sealed class NoteQueueTests
{
    /// <summary>How long real time is given for one note.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    /// <summary>
    /// A note handed over in the very moment the writer finds nothing left and goes is written too, and never left to
    /// wait for the note after it. That moment is short, so it is tried many times.
    /// </summary>
    [Test]
    public void ANoteHandedOver_AsTheWriterLeaves_IsWritten()
    {
        int written = 0;
        var queue = new NoteQueue<string>(_ => Interlocked.Increment(ref written));

        for (int note = 1; note <= 20_000; note++)
        {
            // The next one is handed over as soon as this one is written, while its writer still looks for another.
            queue.Hand("note");
            WaitUntilWritten(note);
            Assert.That(Volatile.Read(ref written), Is.EqualTo(note), "a note was never written");
        }

        Assert.That(queue.AllWritten.Wait(Patience), Is.True, "nobody said that all is written");

        // Never sleeps, or the writer would be long gone when the next note comes. It gives way, so one core is enough.
        void WaitUntilWritten(int note)
        {
            long since = TimeProvider.System.GetTimestamp();
            var spin = new SpinWait();
            while (Volatile.Read(ref written) < note && TimeProvider.System.GetElapsedTime(since) < Patience)
                spin.SpinOnce(sleep1Threshold: -1);
        }
    }

    /// <summary>
    /// The computer can't start the writer, once or until the queue is full. Nobody who hands a note over hears of it
    /// or waits for that writer, and the next note has everything that waited written, in order.
    /// </summary>
    [TestCase(1, 2)]
    [TestCase(16, 16)]
    public void AWriterThatCantStart_CostsNobodyAnything_AndTheNextNoteTriesAgain(int refusals, int kept)
    {
        var written = new ConcurrentQueue<string>();
        List<Task> waitedFor = [];
        NoteQueue<string> queue = null!;
        queue = new NoteQueue<string>(written.Enqueue)
        {
            // Somebody asks whether all is written just as the writer is refused.
            Scheduler = new RefusingScheduler(refusals, () => waitedFor.Add(queue.AllWritten))
        };

        for (int note = 1; note <= refusals; note++)
        {
            string refused = $"{note}";
            Assert.That(() => queue.Hand(refused), Throws.Nothing);
        }

        Assert.That(waitedFor.Select(task => task.IsCompleted), Is.All.True.And.Exactly(refusals).Items,
            "whoever waited for a writer that never came");
        Assert.That(written, Is.Empty);

        queue.Hand($"{refusals + 1}");
        Assert.That(queue.AllWritten.Wait(Patience), Is.True, "nobody said that all is written");
        Assert.That(written, Is.EqualTo(Enumerable.Range(1, kept).Select(note => $"{note}")));
    }

    /// <summary>Refuses to start this many tasks, as a computer with no memory left for a thread does.</summary>
    private sealed class RefusingScheduler(int refusals, Action onRefusal) : TaskScheduler
    {
        private int _refusalsLeft = refusals;

        /// <inheritdoc />
        protected override void QueueTask(Task task)
        {
            if (_refusalsLeft-- > 0)
            {
                onRefusal();
                throw new InsufficientMemoryException();
            }

            new Thread(() => TryExecuteTask(task)) { IsBackground = true }.Start();
        }

        /// <inheritdoc />
        protected override bool TryExecuteTaskInline(Task task, bool taskWasPreviouslyQueued) => false;

        /// <inheritdoc />
        protected override IEnumerable<Task> GetScheduledTasks() => [];
    }
}
