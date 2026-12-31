using System.Collections.Concurrent;
using Nagwag.Devices.Contract.Kept;
using Nagwag.Packs.Watch.Photos.Streaming;
using Nagwag.Testing.Clocks;

namespace Nagwag.Packs.Watch.Tests.Photos.Streaming;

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
    private readonly ConcurrentQueue<StreamPart> _heard = new();
    private readonly StagedQueue _queue;
    private readonly EyePhotoStream _stream;
    private StreamTrouble? _against;
    private int _checks;

    /// <summary>One that has read nothing yet.</summary>
    public EyePhotoStreamTests()
    {
        _queue = new StagedQueue(_clock);
        _stream = new EyePhotoStream(_queue.Source, StreamLimits.Default, _clock);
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
        _queue.Take(9);
        _ = RunAsync();
        await _queue.PassAsync(1, () => _queue.Take());

        Assert.That(Places(), Is.EqualTo(new[] { 10L }));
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
        var run = _stream.RunAsync(CheckAsync, part =>
        {
            _heard.Enqueue(part);
            _stop.Cancel();
        }, _stop.Token);
        _queue.Take();
        // The first look passes over what is there, so these come with the second.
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

    /// <summary>An Eye that stays away is let go after ten lines, and never asked without an end.</summary>
    [Test]
    public async Task AnEyeThatStaysAway_IsLetGo()
    {
        _queue.IsCut = true;
        var run = RunAsync();
        await PassUntilDoneAsync(run);

        Assert.That((await run, _queue.Opened), Is.EqualTo((StreamTrouble.EyeLost, 10)));
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _stop.Cancel();
        _stop.Dispose();
    }

    private Task<StreamTrouble> RunAsync() =>
        Task.Run(() => _stream.RunAsync(CheckAsync, _heard.Enqueue, _stop.Token));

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
