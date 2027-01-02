using System.Collections.Concurrent;
using Nagwag.Devices.Contract.Kept;
using Nagwag.Packs.Watch.Photos.Losing;
using Nagwag.Packs.Watch.Photos.Streaming;
using Nagwag.Packs.Watch.Photos.Streaming.Following;
using Nagwag.Testing.Clocks;

namespace Nagwag.Packs.Watch.Tests.Photos.Streaming.Following;

/// <summary>
/// How the Eye's queue is followed: each photo once and in order, whatever happens to the line or to the Eye, and not a
/// word to the Eye once nobody wants photos any more.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class EyePhotoStreamTests : IDisposable
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    private readonly DeadlineClock _clock = new(new DateTimeOffset(2027, 1, 10, 18, 0, 0, TimeSpan.Zero));
    private readonly CancellationTokenSource _stop = new();
    private readonly CancellationTokenSource _enough = new();
    private readonly ConcurrentQueue<StreamPart> _heard = new();
    private readonly ConcurrentQueue<LossCause> _mayMiss = new();
    private readonly StagedQueue _queue;
    private readonly EyePhotoStream _stream;
    private StreamTrouble? _against;
    private int _checks;
    private long _passedOver;

    /// <summary>One that has read nothing yet.</summary>
    public EyePhotoStreamTests()
    {
        _queue = new StagedQueue(_clock);
        _stream = new EyePhotoStream(_queue.Source, StreamLimits.Default, (_, _, _) => { }, _clock);
    }

    /// <summary>Each photo comes once, in order and with a number of its own, also many at once.</summary>
    [Test]
    public async Task Photos_ComeInOrder_AndNoneTwice()
    {
        _ = RunAsync();
        await _queue.PassAsync(3, () => _queue.Take());
        await _queue.PassAsync(1, () => _queue.Take(11));

        Assert.Multiple(() =>
        {
            Assert.That(Places(), Is.EqualTo(Enumerable.Range(1, 14)));
            Assert.That(_heard.Select(part => part.Photo!.CaptureSequence), Is.Ordered.And.Unique);
        });
    }

    /// <summary>
    /// What the Eye still took after a stop, such as while the person had asked for quiet, is never handed on later.
    /// </summary>
    [Test]
    public async Task WhatWasTakenWhileNobodyWantedIt_IsPassedOver()
    {
        _queue.Take(6);
        _queue.Miss(3, GapReason.QueueFull);
        _clock.Advance(TimeSpan.FromSeconds(1));
        _ = RunAsync();
        await _queue.PassAsync(1, () => _queue.Take());

        Assert.That((string.Join(' ', Places()), _passedOver), Is.EqualTo(("10", 9)));
    }

    /// <summary>The Eye is asked again every three seconds, well within the ten its watch holds.</summary>
    [Test]
    public async Task TheWatch_IsAskedForAgain_EveryThreeSeconds()
    {
        _ = RunAsync();
        await _queue.PassAsync(24);

        Assert.That((_queue.Asks, _checks), Is.EqualTo((5, 5)));
    }

    /// <summary>After the stop the Eye hears nothing more, and nothing more is handed on.</summary>
    [Test]
    public async Task AfterTheStop_NothingIsAsked_AndNothingHandedOn()
    {
        var run = RunAsync();
        await _queue.PassAsync(2, () => _queue.Take());
        await _stop.CancelAsync();
        Assert.CatchAsync<OperationCanceledException>(() => run.WaitAsync(Patience));
        var (asks, reads) = (_queue.Asks, _queue.Reads);

        _queue.Take(3);
        _clock.Advance(TimeSpan.FromSeconds(30));

        Assert.That((_queue.Asks, _queue.Reads, _heard.Count), Is.EqualTo((asks, reads, 2)));
    }

    /// <summary>A stop in the middle of a read counts at once: of the photos in it only those before it come.</summary>
    [Test]
    public async Task AStopInTheMiddleOfARead_CutsItThere()
    {
        var run = _stream.RunAsync(MakeRun(part =>
        {
            _heard.Enqueue(part);
            _stop.Cancel();
        }), _enough.Token, _stop.Token);
        while (!_clock.Runs(TimeSpan.FromMilliseconds(500))) await Task.Delay(2);
        _queue.Take(3);
        _clock.Advance(TimeSpan.FromMilliseconds(500));

        Assert.CatchAsync<OperationCanceledException>(() => run.WaitAsync(Patience));
        Assert.That(_heard, Has.Count.EqualTo(1));
    }

    /// <summary>A photo the Eye doesn't have comes as a gap with its reason and its count.</summary>
    [Test]
    public async Task AGap_KeepsItsReason()
    {
        _ = RunAsync();
        await _queue.PassAsync(1, () => _queue.Take());
        await _queue.PassAsync(1, () => _queue.Miss(3, GapReason.Heat));
        await _queue.PassAsync(1, () => _queue.Take());

        Assert.That(_heard.Select(part => (part.Number.Place, part.Photo is null, part.Why, part.Missing)),
            Is.EqualTo(new (long, bool, GapReason?, long)[]
                { (1, false, null, 0), (2, true, GapReason.Heat, 3), (5, false, null, 0) }));
    }

    /// <summary>What is taken while the line is lost is still the Eye's, and comes over the next line.</summary>
    [Test]
    public async Task ALostLine_CostsNoPhoto()
    {
        _ = RunAsync();
        await _queue.PassAsync(2, () => _queue.Take());
        _queue.IsCut = true;
        await _queue.PassAsync(6, () => _queue.Take());
        _queue.IsCut = false;
        await _queue.PassAsync(4);

        Assert.That(Places(), Is.EqualTo(Enumerable.Range(1, 8)));
    }

    /// <summary>A read that hangs is given up, and costs no photo either.</summary>
    [Test]
    public async Task AReadThatHangs_IsGivenUp()
    {
        _ = RunAsync();
        await _queue.PassAsync(1);
        _queue.Hangs = true;
        _queue.Take();
        _clock.Advance(TimeSpan.FromMilliseconds(500));
        while (_queue.Reads < 3) await Task.Delay(2);
        _queue.Hangs = false;
        _clock.Advance(StreamLimits.Default.CallTime);
        await _queue.PassAsync(3);

        Assert.That((_queue.Opened, _heard.Count), Is.EqualTo((2, 1)));
    }

    /// <summary>
    /// An Eye that was started again is looked at before anything of it comes in, and then read from its first photo.
    /// </summary>
    [Test]
    public async Task AnEyeStartedAgain_IsLookedAt_AndReadFromItsFirstPhoto()
    {
        _ = RunAsync();
        await _queue.PassAsync(2, () => _queue.Take());
        var checks = _checks;
        _queue.Restart();
        _queue.Take(2);
        await _queue.PassAsync(4);

        Assert.That((_checks > checks, string.Join(' ', Places())), Is.EqualTo((true, "1 2 1 2")));
        Assert.That(_mayMiss, Is.EqualTo(new[] { LossCause.EyeRestarted }), "what it held then can't be counted");
    }

    /// <summary>
    /// What made way while the Eye couldn't be reached was lost to the network, for as long as that lasted. What makes
    /// way later was not.
    /// </summary>
    [Test]
    public async Task WhatMadeWayWhileTheLineWasLost_IsTheNetworks()
    {
        _ = RunAsync();
        await _queue.PassAsync(2, () => _queue.Take());
        _queue.IsCut = true;
        await _queue.PassAsync(8);
        _queue.Miss(3, GapReason.QueueFull);
        _queue.IsCut = false;
        await _queue.PassAsync(4);
        await _queue.PassAsync(1, () => _queue.Miss(2, GapReason.QueueFull));

        var losses = _heard.Where(part => part.Photo is null).Select(part => part.ToLoss(default)).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(losses.Select(loss => (loss.Cause, loss.Photos)),
                Is.EqualTo(new[] { (LossCause.Network, 3L), (LossCause.EyeFull, 2L) }));
            Assert.That(losses[0].Away, Is.InRange(TimeSpan.FromSeconds(4), TimeSpan.FromSeconds(6)));
        });
    }

    /// <summary>
    /// Once no more photos are wanted those of before still come, the Eye isn't asked for more, and one of afterwards
    /// is left.
    /// </summary>
    [Test]
    public async Task Enough_StillBringsWhatWasTakenBefore()
    {
        var run = RunAsync();
        await _queue.PassAsync(2, () => _queue.Take());
        _queue.Take(6);
        await _enough.CancelAsync();
        var asks = _queue.Asks;
        await _queue.PassAsync(2);
        _queue.Take();
        await PassUntilDoneAsync(run);

        Assert.That((await run, _queue.Asks, string.Join(' ', Places())),
            Is.EqualTo(((StreamTrouble?)null, asks, "1 2 3 4 5 6 7 8")));
    }

    /// <summary>Two computers that read one Eye each have every photo, since each knows its own last number.</summary>
    [Test]
    public async Task TwoComputers_EachHaveEveryPhoto()
    {
        var others = new ConcurrentQueue<StreamPart>();
        var other = new EyePhotoStream(_queue.Source, StreamLimits.Default, (_, _, _) => { }, _clock);
        var run = MakeRun(others.Enqueue);
        _ = RunAsync();
        _ = Task.Run(() => other.RunAsync(run, _enough.Token, _stop.Token));
        for (var photo = 0; photo < 6; photo++)
        {
            await _queue.PassAsync(1);
            _queue.Take();
            await Task.Delay(20);
        }

        await _queue.PassAsync(2);
        Assert.That(() => (_heard.Count, others.Count), Is.EqualTo((6, 6)).After(5000, 20));
    }

    /// <summary>
    /// When the Eye stays away too long, that photos may be missing is said, and the next movement goes on where this
    /// one broke off. After a quiet in between it doesn't.
    /// </summary>
    [TestCase(0, "1 2 3")]
    [TestCase(2, "1 3")]
    public async Task AnEyeThatComesBack_IsReadFromWhereItBrokeOff(int quietChanges, string places)
    {
        var run = RunAsync();
        await _queue.PassAsync(1, () => _queue.Take());
        _queue.Take();
        _queue.IsCut = true;
        await PassUntilDoneAsync(run);
        _queue.IsCut = false;
        _ = RunAsync(quietChanges);
        await _queue.PassAsync(1, () => _queue.Take());

        Assert.That((string.Join(' ', Places()), _mayMiss.Single()), Is.EqualTo((places, LossCause.Network)));
    }

    /// <summary>Another Eye's photos never reach this chat, though it answers at the same address.</summary>
    [Test]
    public async Task AnotherEye_EndsIt_WithNoneOfItsPhotos()
    {
        var run = RunAsync();
        await _queue.PassAsync(1, () => _queue.Take());
        _queue.Restart();
        _queue.Take(2);
        _against = StreamTrouble.AnotherEye;
        await PassUntilDoneAsync(run);

        Assert.That((await run, _heard.Count), Is.EqualTo((StreamTrouble.AnotherEye, 1)));
    }

    /// <summary>The Eye says no to a watch's first ask, since nobody had asked before. It is asked again.</summary>
    [Test]
    public async Task TheFirstNo_IsWaitedOut()
    {
        _queue.Says = StreamTrouble.NotAllowed;
        _ = RunAsync();
        await _queue.PassAsync(2);
        _queue.Says = null;
        await _queue.PassAsync(2, () => _queue.Take());

        Assert.That(_heard, Is.Not.Empty);
    }

    /// <summary>
    /// An Eye that goes on saying no is let go after three seconds, and one that is too warm or offers none at once.
    /// </summary>
    [TestCase(StreamTrouble.NotAllowed, 7)]
    [TestCase(StreamTrouble.TooWarm, 1)]
    [TestCase(StreamTrouble.WarmthUnread, 1)]
    [TestCase(StreamTrouble.NotOffered, 1)]
    public async Task ANo_EndsIt(StreamTrouble trouble, int asks)
    {
        _queue.Says = trouble;
        var run = RunAsync();
        await PassUntilDoneAsync(run);

        Assert.That((await run, _queue.Asks, _queue.Reads), Is.EqualTo((trouble, asks, 0)));
    }

    /// <summary>An Eye that gets too warm meanwhile ends it at the next ask.</summary>
    [Test]
    public async Task WarmthMeanwhile_EndsIt()
    {
        var run = RunAsync();
        await _queue.PassAsync(2, () => _queue.Take());
        _queue.Says = StreamTrouble.TooWarm;
        await PassUntilDoneAsync(run);

        Assert.That((await run, _queue.Asks), Is.EqualTo((StreamTrouble.TooWarm, 2)));
    }

    /// <summary>
    /// A line so slow that each read has one new photo already still brings every photo of thirty seconds.
    /// </summary>
    [Test]
    public async Task ASlowLine_StillBringsEveryPhoto()
    {
        _queue.ReadTakes = TimeSpan.FromMilliseconds(600);
        _ = RunAsync();
        // The first second has no photo, since one of the very beginning may be of before it for all anybody knows.
        for (var tenth = -10; tenth < 300; tenth++)
        {
            if (tenth >= 0 && tenth % 5 == 0) _queue.Take();
            await PassATenthAsync();
        }

        var whileItRan = _heard.Count;
        for (var tenth = 0; tenth < 50; tenth++) await PassATenthAsync();

        Assert.Multiple(() =>
        {
            Assert.That(whileItRan, Is.GreaterThan(50));
            Assert.That(Places(), Is.EqualTo(Enumerable.Range(1, 60)));
        });

        async Task PassATenthAsync()
        {
            await Task.Delay(1);
            _clock.Advance(TimeSpan.FromMilliseconds(100));
        }
    }

    /// <summary>
    /// A photo that waited for its strip while the queue was read to its end counts from when it was taken, so nobody
    /// takes it for one of after a movement.
    /// </summary>
    [Test]
    public async Task APhotoThatWaitedForItsStrip_IsAsOldAsItIs()
    {
        _ = RunAsync();
        await _queue.PassAsync(1);
        _queue.WithoutStrip = 1;
        _queue.Take();
        var takenAt = _clock.GetTimestamp();
        await _queue.PassAsync(5);
        _queue.WithoutStrip = null;
        await _queue.PassAsync(1);

        Assert.That(_heard.Single().Photo!.AskedAt, Is.LessThanOrEqualTo(takenAt));
    }

    /// <summary>When the Eye takes no more photos, those it has already still come before this ends.</summary>
    [TestCase(StreamTrouble.TooWarm)]
    [TestCase(StreamTrouble.NotAllowed)]
    public async Task WhatTheEyeStillHas_ComesBeforeTheEnd(StreamTrouble trouble)
    {
        var run = RunAsync();
        // The next ask is due at the seventh pause, where these come just before the Eye says no.
        await _queue.PassAsync(5, () => _queue.Take());
        await _queue.PassAsync(1, () =>
        {
            _queue.Take(6);
            _queue.Says = trouble;
        });
        await PassUntilDoneAsync(run);

        Assert.That((await run, string.Join(' ', Places())),
            Is.EqualTo((trouble, "1 2 3 4 5 6 7 8 9 10 11")));
    }

    /// <summary>An Eye that stays away is let go after ten lines, and never asked without an end.</summary>
    [Test]
    public async Task AnEyeThatStaysAway_IsLetGo()
    {
        _queue.IsCut = true;
        var run = RunAsync();
        await PassUntilDoneAsync(run);

        Assert.That((await run, _queue.Opened), Is.EqualTo((StreamTrouble.EyeLost, 10)));
    }

    /// <summary>
    /// An Eye whose program is too old to be read is let go at the first read, so its camera isn't kept open for
    /// nothing.
    /// </summary>
    [Test]
    public async Task AnOlderEye_IsLetGoAtOnce()
    {
        _queue.IsOlder = true;
        var run = RunAsync();
        await PassUntilDoneAsync(run);

        Assert.That((await run, _queue.Reads, _queue.Asks), Is.EqualTo((StreamTrouble.OlderEye, 1, 1)));
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _stop.Cancel();
        _stop.Dispose();
        _enough.Dispose();
    }

    private Task<StreamTrouble?> RunAsync(int quietChanges = 0)
    {
        var run = MakeRun(_heard.Enqueue, quietChanges);
        return Task.Run(() => _stream.RunAsync(run, _enough.Token, _stop.Token));
    }

    /// <summary>One that begins now, and tells this of each photo and gap.</summary>
    private StreamRun MakeRun(Action<StreamPart> hear, int quietChanges = 0) => new(CheckAsync, part =>
    {
        hear(part);
        return Task.CompletedTask;
    }, passed => Interlocked.Add(ref _passedOver, passed), _mayMiss.Enqueue, _clock.GetTimestamp(), quietChanges);

    /// <summary>What stands against asking the Eye.</summary>
    private Task<StreamTrouble?> CheckAsync(CancellationToken stop)
    {
        Interlocked.Increment(ref _checks);
        return Task.FromResult(_against);
    }

    /// <summary>Lets time pass until it has ended by itself.</summary>
    private async Task PassUntilDoneAsync(Task run)
    {
        using var over = new CancellationTokenSource(Patience);
        while (!run.IsCompleted)
        {
            if (_clock.Runs(TimeSpan.FromMilliseconds(500)) || _clock.Runs(TimeSpan.FromSeconds(1)))
                _clock.Advance(TimeSpan.FromMilliseconds(500));
            await Task.Delay(2, over.Token);
        }
    }

    private IEnumerable<long> Places() => _heard.Select(part => part.Number.Place);
}
