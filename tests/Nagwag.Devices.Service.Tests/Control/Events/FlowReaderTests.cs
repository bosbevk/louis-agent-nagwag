using System.Runtime.CompilerServices;
using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Events.Failures;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Control.Events;
using Nagwag.Devices.Service.Messages.Control;
using Nagwag.Devices.Service.Settings.Retries;
using Nagwag.Devices.Service.Tests.Health.Fakes;
using Nagwag.Devices.Service.Tests.Health.Reporting;

namespace Nagwag.Devices.Service.Tests.Control.Events;

/// <summary>
/// The flow reader opens the event flow again after each loss, waiting twice as long each time up to the longest wait,
/// by default one, two, then every four seconds, and from the first wait again once it opens; any other failure, or a
/// flow that ends, stops it at once, and the service's stop ends it with no further try.
/// </summary>
public class FlowReaderTests
{
    /// <summary>How long a test waits, in real time, for what should come.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    /// <summary>The smallest step the clock takes, a moment before a wait ends.</summary>
    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(1);

    private WatchedClock _clock = null!;
    private PretendEventFlow _flow = null!;
    private ControlQueue _queue = null!;
    private RecordingLogger<FlowReader> _logger = null!;
    private CancellationTokenSource _stop = null!;

    /// <summary>A pretend flow, not open, a queue, a logger and a clock no timer is made on yet.</summary>
    [SetUp]
    public void SetUp()
    {
        _clock = new WatchedClock();
        _flow = new PretendEventFlow();
        _queue = new ControlQueue();
        _logger = new RecordingLogger<FlowReader>();
        _stop = new CancellationTokenSource();
    }

    /// <summary>Lets the service's stop go.</summary>
    [TearDown]
    public void TearDown() => _stop.Dispose();

    /// <summary>
    /// A flow that won't open is tried again after one, two, then four seconds, and every four after.
    /// </summary>
    [Test]
    public async Task AFlowThatWontOpen_IsTriedAgain_AfterOneTwoThenEveryFourSeconds()
    {
        _flow.HoldDown();
        var running = Reader(_flow).RunAsync(_stop.Token);

        List<bool> tries = [];
        foreach (var seconds in new[] { 1, 2, 4, 4, 4 })
            tries.Add(await NextTryComesAfterAsync(TimeSpan.FromSeconds(seconds)));

        Assert.Multiple(() =>
        {
            Assert.That(tries, Is.All.True, "each try came exactly after its wait");
            Assert.That(running.IsCompleted, Is.False);
        });
        await StopAsync(running);
    }

    /// <summary>
    /// With a first wait of half a second and a longest of three, the waits double from the first up to the longest,
    /// and the outage's line says both.
    /// </summary>
    [Test]
    public async Task OtherWaits_DoubleFromTheFirstUpToTheLongest_AndTheLineSaysThem()
    {
        _flow.HoldDown();
        var waits = new RetriesOptions
        {
            BoardFirstWait = TimeSpan.FromSeconds(0.5),
            BoardLongestWait = TimeSpan.FromSeconds(3)
        };
        var running = Reader(_flow, waits).RunAsync(_stop.Token);

        List<bool> tries = [];
        foreach (var seconds in new[] { 0.5, 1, 2, 3, 3 })
            tries.Add(await NextTryComesAfterAsync(TimeSpan.FromSeconds(seconds)));

        Assert.Multiple(() =>
        {
            Assert.That(tries, Is.All.True, "each try came exactly after its wait");
            Assert.That(_logger.Lines.Single().Text,
                Does.Contain("waiting\n00:00:00.5000000 at first and twice as long each time after, up to 00:00:03,"));
        });
        await StopAsync(running);
    }

    /// <summary>
    /// A connection lost while the flow is read is opened again a second later, and the reading goes on.
    /// </summary>
    [Test]
    public async Task ALostConnection_IsOpenedAgain_AndTheReadingGoesOn()
    {
        FlowInput before = new FlowInput.AlertControl(AlertRequestId.New(), AlertControlKind.Request);
        FlowInput after = new FlowInput.AlertControl(AlertRequestId.New(), AlertControlKind.Clear);
        var running = Reader(_flow).RunAsync(_stop.Token);
        _flow.Send(before);
        var readBefore = await NextOnTheQueueAsync();

        _flow.Drop();
        var opened = await NextTryComesAfterAsync(TimeSpan.FromSeconds(1));
        _flow.Send(after);

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(readBefore, Is.EqualTo(new ControlInput.FromFlow(before)));
            Assert.That(opened, Is.True, "opened again a second after the loss");
            Assert.That(await NextOnTheQueueAsync(), Is.EqualTo(new ControlInput.FromFlow(after)));
        });
        await StopAsync(running);
    }

    /// <summary>Once the flow opens, the next loss waits one second again, not where the waits had got to.</summary>
    [Test]
    public async Task AnOpenFlow_StartsTheWaitsAgainFromOneSecond()
    {
        _flow.HoldDown();
        var running = Reader(_flow).RunAsync(_stop.Token);
        await NextTryComesAfterAsync(TimeSpan.FromSeconds(1));
        await NextTryComesAfterAsync(TimeSpan.FromSeconds(2));
        _flow.Restore();
        var openedAfterFour = await NextTryComesAfterAsync(TimeSpan.FromSeconds(4));

        await UntilAsync(() => _logger.Lines.Count == 2);
        _flow.Drop();
        var openedAfterOne = await NextTryComesAfterAsync(TimeSpan.FromSeconds(1));

        Assert.Multiple(() =>
        {
            Assert.That(openedAfterFour, Is.True, "opened on the try four seconds after the last");
            Assert.That(openedAfterOne, Is.True, "tried a second after the next loss");
        });
        await StopAsync(running);
    }

    /// <summary>What the board sends while the flow is down reaches the queue once it opens, in its order.</summary>
    [Test]
    public async Task WhatIsSentWhileTheFlowIsDown_ReachesTheQueueOnceItOpens()
    {
        FlowInput first = new FlowInput.AlertControl(AlertRequestId.New(), AlertControlKind.Request);
        FlowInput second = new FlowInput.EventOutcome(DeviceEventId.New(), "front-yard", OutcomeKind.Accepted);
        var running = Reader(_flow).RunAsync(_stop.Token);
        await UntilAsync(() => _flow.Attempts == 1);

        _flow.Drop();
        _flow.Send(first);
        _flow.Send(second);
        await NextTryComesAfterAsync(TimeSpan.FromSeconds(1));

        Assert.That(new[] { await NextOnTheQueueAsync(), await NextOnTheQueueAsync() },
            Is.EqualTo(new[] { new ControlInput.FromFlow(first), new ControlInput.FromFlow(second) }));
        await StopAsync(running);
    }

    /// <summary>
    /// The cases of a flow that stops on its own: it ends, or its read is cancelled by no stop of ours.
    /// </summary>
    private static IEnumerable<TestCaseData> FlowsThatStop()
    {
        yield return new TestCaseData(new ScriptedFlow()).SetArgDisplayNames("it ends");
        yield return new TestCaseData(new ScriptedFlow(onRead: new OperationCanceledException()))
            .SetArgDisplayNames("its read is cancelled");
    }

    /// <summary>
    /// A flow that stops while the camera still reads it stops the reader, with why, and isn't tried again.
    /// </summary>
    [TestCaseSource(nameof(FlowsThatStop))]
    public void AFlowThatStopsOnItsOwn_StopsTheReader_WithWhy(ScriptedFlow flow)
    {
        var running = Reader(flow).RunAsync(_stop.Token);

        Assert.Multiple(() =>
        {
            Assert.That(async () => await running, Throws.InvalidOperationException
                .With.Message.EqualTo(MessageText.Template(ControllerMessage.EventFlowEnded)));
            Assert.That(flow.Attempts, Is.EqualTo(1));
            Assert.That(_clock.HasATimer, Is.False);
        });
    }

    /// <summary>
    /// The cases of a failure that isn't a lost connection, as the flow's open or its read throws it.
    /// </summary>
    private static IEnumerable<TestCaseData> FailuresThatArentALoss()
    {
        yield return new TestCaseData(new ScriptedFlow(onOpen: new UnauthorizedAccessException()))
            .SetArgDisplayNames("the open is refused");
        yield return new TestCaseData(new ScriptedFlow(onRead: new InvalidDataException()))
            .SetArgDisplayNames("an input can't be read");
        yield return new TestCaseData(new ScriptedFlow(onRead: new NullReferenceException()))
            .SetArgDisplayNames("the code is wrong");
    }

    /// <summary>A failure that isn't a lost connection stops the reader as it is, and isn't tried again.</summary>
    [TestCaseSource(nameof(FailuresThatArentALoss))]
    public void AFailureThatIsntALoss_StopsTheReader_WithNoTry(ScriptedFlow flow)
    {
        var running = Reader(flow).RunAsync(_stop.Token);

        Assert.Multiple(() =>
        {
            Assert.That(async () => await running, Throws.Exception.SameAs(flow.Failure));
            Assert.That(flow.Attempts, Is.EqualTo(1));
            Assert.That(_clock.HasATimer, Is.False);
        });
    }

    /// <summary>The service's stop while the reader waits to try again ends it, and no try comes after.</summary>
    [Test]
    public async Task TheServicesStop_WhileItWaits_EndsTheReader_WithNoFurtherTry()
    {
        _flow.HoldDown();
        var running = Reader(_flow).RunAsync(_stop.Token);
        await _clock.NextTimerMadeAsync(Patience);

        await _stop.CancelAsync();
        _clock.Advance(TimeSpan.FromMinutes(1));

        Assert.Multiple(() =>
        {
            Assert.That(async () => await running, Throws.InstanceOf<OperationCanceledException>());
            Assert.That(_flow.Attempts, Is.EqualTo(1));
        });
    }

    /// <summary>The service's stop while the reader reads ends it, with no other open and no wait.</summary>
    [Test]
    public async Task TheServicesStop_WhileItReads_EndsTheReader_WithNoFurtherTry()
    {
        var running = Reader(_flow).RunAsync(_stop.Token);
        await UntilAsync(() => _flow.Attempts == 1);

        await _stop.CancelAsync();

        Assert.Multiple(() =>
        {
            Assert.That(async () => await running, Throws.InstanceOf<OperationCanceledException>());
            Assert.That(_flow.Attempts, Is.EqualTo(1));
            Assert.That(_clock.HasATimer, Is.False);
        });
    }

    /// <summary>An outage is logged once as it starts, however many tries it takes, and once as it ends.</summary>
    [Test]
    public async Task AnOutage_IsLoggedOnceAsItStarts_AndOnceAsItEnds()
    {
        _flow.HoldDown();
        var running = Reader(_flow).RunAsync(_stop.Token);
        await NextTryComesAfterAsync(TimeSpan.FromSeconds(1));
        await NextTryComesAfterAsync(TimeSpan.FromSeconds(2));
        _flow.Restore();
        await NextTryComesAfterAsync(TimeSpan.FromSeconds(4));

        await UntilAsync(() => _logger.Lines.Count == 2);

        Assert.Multiple(() =>
        {
            Assert.That(_logger.Lines.Select(line => line.Level),
                Is.EqualTo(new[] { LogLevel.Warning, LogLevel.Information }));
            Assert.That(_logger.Lines[0].Text, Does.Contain(nameof(FlowLostException)));
            Assert.That(_logger.Lines[1].Text,
                Is.EqualTo(MessageText.Template(ControllerMessage.EventFlowRecovered)));
        });
        await StopAsync(running);
    }

    /// <summary>The reader over this flow, on the test's clock, queue and logger.</summary>
    private FlowReader Reader(IEventFlow flow, RetriesOptions? retries = null) =>
        new(flow, _queue, _clock, Options.Create(retries ?? new RetriesOptions()), _logger);

    /// <summary>
    /// Whether the pretend flow's next try comes exactly this long after the reader starts to wait: not a moment
    /// before, and as the wait ends.
    /// </summary>
    private async Task<bool> NextTryComesAfterAsync(TimeSpan wait)
    {
        if (!await _clock.NextTimerMadeAsync(Patience))
            return false;

        var before = _flow.Attempts;
        _clock.Advance(wait - Moment);
        var early = _flow.Attempts != before;
        _clock.Advance(Moment);
        return !early && await UntilAsync(() => _flow.Attempts > before);
    }

    /// <summary>The next input on the controller's queue, or a timeout once the test's patience runs out.</summary>
    private async Task<ControlInput> NextOnTheQueueAsync()
    {
        using var patience = new CancellationTokenSource(Patience);
        await foreach (var input in _queue.ReadAllAsync(patience.Token))
            return input;

        // The queue never ends, so a read only comes here if that broke.
        throw new AssertionException(nameof(NextOnTheQueueAsync));
    }

    /// <summary>
    /// Waits, in real time, until this holds, and says whether it did before the test's patience ran out.
    /// </summary>
    private static async Task<bool> UntilAsync(Func<bool> holds)
    {
        using var patience = new CancellationTokenSource(Patience);
        while (!holds())
        {
            if (patience.IsCancellationRequested)
                return false;
            await Task.Delay(TimeSpan.FromMilliseconds(5), CancellationToken.None);
        }

        return true;
    }

    /// <summary>Stops the service, and waits for the reader to end as stopped.</summary>
    private async Task StopAsync(Task running)
    {
        await _stop.CancelAsync();
        Assert.That(async () => await running, Throws.InstanceOf<OperationCanceledException>());
    }

    /// <summary>
    /// A flow that does what a pretend board never does: it fails on its open or its read with a failure the test
    /// gives, or its read ends.
    /// </summary>
    public sealed class ScriptedFlow(Exception? onOpen = null, Exception? onRead = null) : IEventFlow
    {
        /// <summary>The failure it throws, if any.</summary>
        public Exception? Failure => onOpen ?? onRead;

        /// <summary>How many times a reader opened it.</summary>
        public int Attempts { get; private set; }

        /// <summary>Opens, or throws the open's failure.</summary>
        public Task OpenAsync(CancellationToken cancellationToken)
        {
            Attempts++;
            return onOpen is null ? Task.CompletedTask : Task.FromException(onOpen);
        }

        /// <summary>Throws the read's failure once it is read, or ends with nothing.</summary>
        public async IAsyncEnumerable<FlowInput> ReadAllAsync(
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.Yield();
            if (onRead is not null)
                throw onRead;

            yield break;
        }
    }
}
