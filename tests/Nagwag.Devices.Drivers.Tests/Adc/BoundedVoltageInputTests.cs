using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Drivers.Adc;

namespace Nagwag.Devices.Drivers.Tests.Adc;

/// <summary>
/// Every read of a voltage input ends within its owner's deadline, and one that hangs keeps the next from starting.
/// </summary>
public sealed class BoundedVoltageInputTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromMilliseconds(80);
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    private FakeTimeProvider _time = null!;
    private HeldInput _input = null!;
    private BoundedVoltageInput _bounded = null!;

    /// <summary>An input whose every read hangs until the test answers it, behind the deadline.</summary>
    [SetUp]
    public void HoldTheInput()
    {
        _time = new FakeTimeProvider();
        _input = new HeldInput();
        _bounded = new BoundedVoltageInput(_input, Deadline, _time);
    }

    /// <summary>
    /// A read that never answers ends at the deadline and not a tick before, as a timeout, whether the input ignores
    /// its token or ends its own read by it.
    /// </summary>
    [Test]
    public async Task AReadThatNeverReturns_EndsAtItsDeadline_AsATimeout([Values] bool heedsItsToken)
    {
        _input.HeedsItsToken = heedsItsToken;
        var read = _bounded.ReadVoltsAsync(CancellationToken.None);

        _time.Advance(Deadline - Tick);
        bool endedEarly = read.IsCompleted;
        _time.Advance(Tick);

        Assert.That(endedEarly, Is.False);
        Assert.That(await EndingOfAsync(read), Is.TypeOf<TimeoutException>());
    }

    /// <summary>
    /// While a read it gave up on still hangs, the next one starts none beside it, waits out its own deadline and ends
    /// as a timeout too.
    /// </summary>
    [Test]
    public async Task AReadAskedWhileOneHangs_StartsNoSecondRead_AndEndsAtItsDeadline()
    {
        await GiveUpOnAReadAsync();

        var second = _bounded.ReadVoltsAsync(CancellationToken.None);
        _time.Advance(Deadline - Tick);
        bool endedEarly = second.IsCompleted;
        _time.Advance(Tick);

        Assert.That(endedEarly, Is.False);
        Assert.That(await EndingOfAsync(second), Is.TypeOf<TimeoutException>());
        Assert.That(_input.Reads, Has.Count.EqualTo(1));
    }

    /// <summary>
    /// Once the hung read has answered, the next one reads the wire again. A caller already waiting gets that fresh
    /// answer inside its own deadline, never the old one.
    /// </summary>
    [Test]
    public async Task OnceTheHungReadReturns_TheNextReadRuns()
    {
        await GiveUpOnAReadAsync();
        var waiting = _bounded.ReadVoltsAsync(CancellationToken.None);

        _input.Reads[0].Answer.SetResult(0.5);
        await UntilAsync(() => _input.Reads.Count == 2, "the waiting caller's own read never started");
        _input.Reads[1].Answer.SetResult(1.5);

        Assert.That(await AnswerOfAsync(waiting), Is.EqualTo(1.5));

        var next = _bounded.ReadVoltsAsync(CancellationToken.None);
        await UntilAsync(() => _input.Reads.Count == 3, "the next read never started");
        _input.Reads[2].Answer.SetResult(2.5);

        Assert.That(await AnswerOfAsync(next), Is.EqualTo(2.5));
    }

    /// <summary>
    /// A caller that waited for a hung read has only what is left of its own deadline for the read it then starts.
    /// </summary>
    [Test]
    public async Task AReadStartedLate_StillEndsAtItsCallersDeadline()
    {
        await GiveUpOnAReadAsync();
        var waiting = _bounded.ReadVoltsAsync(CancellationToken.None);

        _time.Advance(Deadline / 2);
        _input.Reads[0].Answer.SetResult(0.5);
        await UntilAsync(() => _input.Reads.Count == 2, "the waiting caller's own read never started");
        _time.Advance(Deadline / 2);

        Assert.That(await EndingOfAsync(waiting), Is.TypeOf<TimeoutException>());
    }

    /// <summary>
    /// The input is told to stop at the deadline, so a read still waiting its turn at the chip is never run late.
    /// </summary>
    [Test]
    public void AReadWalkedAwayFrom_SeesItsTokenCancelled()
    {
        _ = _bounded.ReadVoltsAsync(CancellationToken.None);
        var token = _input.Reads[0].Token;

        _time.Advance(Deadline - Tick);
        bool cancelledEarly = token.IsCancellationRequested;
        _time.Advance(Tick);

        Assert.Multiple(() =>
        {
            Assert.That(cancelledEarly, Is.False);
            Assert.That(token.IsCancellationRequested, Is.True);
        });
    }

    /// <summary>
    /// A caller that gives up gets its own cancellation, at once: in the middle of its read, which is told to stop, and
    /// while it waits for a hung one. A read already given up on starts nothing.
    /// </summary>
    [Test]
    public async Task TheCallersCancel_IsPassedOn_NeverATimeout()
    {
        using var reading = new CancellationTokenSource();
        var read = _bounded.ReadVoltsAsync(reading.Token);
        await reading.CancelAsync();

        Assert.That(await EndingOfAsync(read), Is.InstanceOf<OperationCanceledException>());
        Assert.That(_input.Reads[0].Token.IsCancellationRequested, Is.True);

        // The read it gave up on still hangs, so this caller waits, and then gives up as well.
        using var waiting = new CancellationTokenSource();
        var second = _bounded.ReadVoltsAsync(waiting.Token);
        await waiting.CancelAsync();

        Assert.That(await EndingOfAsync(second), Is.InstanceOf<OperationCanceledException>());

        _input.Reads[0].Answer.SetResult(0.5);
        var already = _bounded.ReadVoltsAsync(new CancellationToken(canceled: true));

        Assert.That(await EndingOfAsync(already), Is.InstanceOf<OperationCanceledException>());
        Assert.That(_input.Reads, Has.Count.EqualTo(1));
    }

    /// <summary>
    /// Two callers that ask in the same instant start one read between them, and both end at their deadline. Many
    /// tries, since the two meet only by chance.
    /// </summary>
    [Test]
    public async Task TwoCallersAtOnce_KeepOneHungReadBetweenThem()
    {
        for (int attempt = 0; attempt < 2000; attempt++)
        {
            HoldTheInput();
            using var together = new Barrier(2);
            var asked = await Task.WhenAll(AskOnceBothAreReadyAsync(together), AskOnceBothAreReadyAsync(together));

            Assert.That(_input.Reads, Has.Count.EqualTo(1), $"attempt {attempt}");

            _time.Advance(Deadline);

            Assert.That(await EndingOfAsync(asked[0].Read), Is.TypeOf<TimeoutException>());
            Assert.That(await EndingOfAsync(asked[1].Read), Is.TypeOf<TimeoutException>());
            Assert.That(_input.Reads, Has.Count.EqualTo(1), $"attempt {attempt}");
        }
    }

    /// <summary>
    /// An input that can't be read says why itself, and the next read runs: thrown at once, and later.
    /// </summary>
    [Test]
    public async Task AReadThatFails_IsPassedOn_AndTheNextReadRuns()
    {
        _input.FailsAtOnce = true;

        Assert.That(await EndingOfAsync(_bounded.ReadVoltsAsync(CancellationToken.None)), Is.TypeOf<IOException>());

        _input.FailsAtOnce = false;
        var later = _bounded.ReadVoltsAsync(CancellationToken.None);
        Assert.That(_input.Reads, Has.Count.EqualTo(1), "the read after one that threw at once");
        _input.Reads[0].Answer.SetException(new IOException());

        Assert.That(await EndingOfAsync(later), Is.TypeOf<IOException>());

        var next = _bounded.ReadVoltsAsync(CancellationToken.None);
        await UntilAsync(() => _input.Reads.Count == 2, "the read after one that failed later never started");
        _input.Reads[1].Answer.SetResult(1.5);

        Assert.That(await AnswerOfAsync(next), Is.EqualTo(1.5));
    }

    /// <summary>
    /// A hung read that fails long after its caller has left leaves no task faulted with nobody to see it, and the next
    /// read runs.
    /// </summary>
    [Test]
    public async Task AReadThatFailsAfterItsCallerLeft_LeavesNoFailureUnseen()
    {
        var failure = new IOException();
        int unseen = 0;
        EventHandler<UnobservedTaskExceptionEventArgs> count = (_, e) =>
        {
            if (e.Exception.Flatten().InnerExceptions.Contains(failure)) Interlocked.Increment(ref unseen);
        };
        TaskScheduler.UnobservedTaskException += count;
        try
        {
            await GiveUpOnAReadAsync();
            _input.Reads[0].Answer.SetException(failure);
            var next = _bounded.ReadVoltsAsync(CancellationToken.None);
            await UntilAsync(() => _input.Reads.Count == 2, "the read after the failed one never started");
            _input.Reads[1].Answer.SetResult(1.5);
            Assert.That(await AnswerOfAsync(next), Is.EqualTo(1.5));

            // A task tells of an unseen failure only once it is collected, so nothing here may still hold it.
            HoldTheInput();
            for (int round = 0; round < 10; round++)
            {
                await Task.Delay(5);
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }

            Assert.That(Volatile.Read(ref unseen), Is.Zero);
        }
        finally
        {
            TaskScheduler.UnobservedTaskException -= count;
        }
    }

    /// <summary>A deadline of no time, or the one that means for ever, is refused.</summary>
    [Test]
    public void ADeadlineOfNothing_IsRefused() =>
        Assert.Multiple(() =>
        {
            Assert.That(() => new BoundedVoltageInput(_input, TimeSpan.Zero, _time),
                Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => new BoundedVoltageInput(_input, Timeout.InfiniteTimeSpan, _time),
                Throws.TypeOf<ArgumentOutOfRangeException>());
        });

    /// <summary>One read taken past its deadline, still hanging in the input.</summary>
    private async Task GiveUpOnAReadAsync()
    {
        var read = _bounded.ReadVoltsAsync(CancellationToken.None);
        _time.Advance(Deadline);

        Assert.That(await EndingOfAsync(read), Is.TypeOf<TimeoutException>());
    }

    /// <summary>Asks for a read on a thread of its own, in the same instant as the other caller.</summary>
    private Task<Asked> AskOnceBothAreReadyAsync(Barrier together) => Task.Run(() =>
    {
        together.SignalAndWait();
        return new Asked(_bounded.ReadVoltsAsync(CancellationToken.None));
    });

    /// <summary>What the read ended with, none for an answer; one still waiting fails the test by name.</summary>
    private static async Task<Exception?> EndingOfAsync(Task<double> read)
    {
        await Task.WhenAny(read, Task.Delay(TimeSpan.FromSeconds(5)));

        Assert.That(read.IsCompleted, Is.True, "the read was still waiting");
        return read.IsCanceled ? new OperationCanceledException() : read.Exception?.InnerException;
    }

    /// <summary>The read's answer, given some real time to arrive.</summary>
    private static async Task<double> AnswerOfAsync(Task<double> read)
    {
        Assert.That(await EndingOfAsync(read), Is.Null);
        return await read;
    }

    /// <summary>Waits, some real time at most, for something another thread is about to do.</summary>
    private static async Task UntilAsync(Func<bool> happened, string otherwise)
    {
        for (int look = 0; look < 5000 && !happened(); look++) await Task.Delay(1);

        Assert.That(happened(), Is.True, otherwise);
    }

    /// <summary>A read that was asked for, wrapped so awaiting the asking doesn't await the read.</summary>
    private sealed record Asked(Task<double> Read);

    /// <summary>One read the input was given: its token, and the answer the test gives it.</summary>
    private sealed record HeldRead(CancellationToken Token, TaskCompletionSource<double> Answer);

    /// <summary>An input whose reads hang until the test answers them, each one kept.</summary>
    private sealed class HeldInput : IVoltageInput
    {
        private readonly Lock _gate = new();
        private readonly List<HeldRead> _reads = [];

        /// <summary>Whether a read ends as soon as its token is cancelled, as one waiting its turn does.</summary>
        public bool HeedsItsToken { get; set; }

        /// <summary>Whether a read throws before it hands back a task.</summary>
        public bool FailsAtOnce { get; set; }

        /// <summary>Every read started so far.</summary>
        public IReadOnlyList<HeldRead> Reads
        {
            get
            {
                lock (_gate) return [.. _reads];
            }
        }

        /// <summary>Starts a read that hangs, or throws.</summary>
        public Task<double> ReadVoltsAsync(CancellationToken cancellationToken)
        {
            if (FailsAtOnce) throw new IOException();

            var read = new HeldRead(cancellationToken,
                new TaskCompletionSource<double>(TaskCreationOptions.RunContinuationsAsynchronously));
            lock (_gate) _reads.Add(read);
            if (HeedsItsToken) cancellationToken.Register(() => read.Answer.TrySetCanceled(cancellationToken));
            return read.Answer.Task;
        }
    }
}
