using System.Collections.Concurrent;
using Nagwag.Devices.Contract.Kept;
using Nagwag.Packs.Watch.Movements.Waking.Following.Packets.Streamed;
using Nagwag.Packs.Watch.Photos.Streaming;
using Nagwag.Packs.Watch.Photos.Streaming.Following;
using Nagwag.Packs.Watch.Tests.Speaking.Voices;
using Nagwag.Testing.Clocks;

namespace Nagwag.Packs.Watch.Tests.Photos.Streaming.Following;

/// <summary>
/// Old photos that wait at the Eye when something moves stay there, and every photo of the movement still comes.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class OldPhotosTests : IDisposable
{
    private static readonly TimeSpan HalfSecond = TimeSpan.FromMilliseconds(500);

    private readonly DeadlineClock _clock = new(new DateTimeOffset(2027, 1, 10, 18, 0, 0, TimeSpan.Zero));
    private readonly CancellationTokenSource _stop = new();
    private readonly ConcurrentQueue<StreamPart> _heard = new();
    private readonly KeptLog<BurstLog> _log = new();
    private readonly StagedQueue _queue;
    private readonly EyePhotoStream _stream;
    private long _passedOver;

    /// <summary>One that has read nothing yet.</summary>
    public OldPhotosTests()
    {
        _queue = new StagedQueue(_clock);
        _stream = new EyePhotoStream(_queue.Source, StreamLimits.Default, new BurstLog(_log).WriteRead, _clock);
    }

    /// <summary>
    /// Of twenty old photos only the five come that are read to be safe, and the first handed on is the movement's. A
    /// program that just started has one read of the oldest first, since it doesn't know the Eye's start yet.
    /// </summary>
    [TestCase(true, "17 18 19 20 21 22 23 24 25")]
    [TestCase(false, "2 3 4 17 18 19 20 21 22 23 24 25")]
    public async Task OldPhotos_StayAtTheEye(bool hasReadBefore, string sent)
    {
        if (hasReadBefore) await ReadOneBeforeAsync();
        else _queue.Miss(1, GapReason.CameraOpening);
        TakeEach(20, HalfSecond);
        var run = BeginMovement();
        TakeEach(4, HalfSecond);
        await FollowAsync(run, 2);

        Assert.Multiple(() =>
        {
            Assert.That(Places(), Is.EqualTo("22 23 24 25"));
            Assert.That(string.Join(' ', _queue.Sent), Is.EqualTo(sent));
            Assert.That(_passedOver, Is.EqualTo(hasReadBefore ? 20 : 21));
        });
    }

    /// <summary>An Eye that is faster or slower than two photos a second costs the movement none.</summary>
    [TestCase(100)]
    [TestCase(1500)]
    public async Task AnotherPace_CostsNoPhoto(int milliseconds)
    {
        await ReadOneBeforeAsync();
        TakeEach(20, TimeSpan.FromMilliseconds(milliseconds));
        var run = BeginMovement();
        TakeEach(12, TimeSpan.FromMilliseconds(milliseconds));
        await FollowAsync(run, 2);

        Assert.That(Places(), Is.EqualTo(string.Join(' ', Enumerable.Range(22, 12))));
    }

    /// <summary>
    /// A photo that still waits for its strip holds up the ones after it and is never skipped, whether it is the
    /// movement's first or the one right where the reading would begin.
    /// </summary>
    [TestCase(22)]
    [TestCase(17)]
    public async Task APhotoThatWaitsForItsStrip_IsNotSkipped(long waiting)
    {
        await ReadOneBeforeAsync();
        TakeEach(20, HalfSecond);
        var run = BeginMovement();
        TakeEach(4, HalfSecond);
        _queue.WithoutStrip = waiting;
        await FollowAsync(run, 2);
        var meanwhile = Places();
        _queue.WithoutStrip = null;
        await _queue.PassAsync(2);

        Assert.That((meanwhile, Places()), Is.EqualTo(("", "22 23 24 25")));
    }

    /// <summary>A gap from before the movement is no loss, also where the reading begins in it.</summary>
    [Test]
    public async Task AGapBeforeTheMovement_IsNoLoss()
    {
        await ReadOneBeforeAsync();
        TakeEach(20, HalfSecond);
        _queue.Miss(6, GapReason.QueueFull);
        var run = BeginMovement();
        TakeEach(2, HalfSecond);
        await FollowAsync(run, 2);

        Assert.That((Places(), _passedOver), Is.EqualTo(("28 29", 26)));
    }

    /// <summary>An Eye that was started again since the last movement is read from its first photo.</summary>
    [Test]
    public async Task AnEyeStartedAgain_IsReadFromItsFirst()
    {
        await ReadOneBeforeAsync();
        _queue.Restart();
        var run = BeginMovement();
        TakeEach(12, HalfSecond);
        await FollowAsync(run, 4);

        Assert.That(Places(), Is.EqualTo(string.Join(' ', Enumerable.Range(1, 12))));
    }

    /// <summary>Each read has a line in the log: its photos, their bytes, its time and the newest one's age.</summary>
    [Test]
    public async Task EachRead_HasItsLine()
    {
        await ReadOneBeforeAsync();
        TakeEach(1, HalfSecond);
        _clock.Advance(HalfSecond);
        await FollowAsync(BeginMovement(), 1);

        var lines = _log.Lines.Select(line => line.Text).ToList();
        Assert.That(lines, Has.Count.EqualTo(_queue.Reads));
        Assert.That(lines, Has.One.EqualTo(
            $"One read of the Eye's queue: 1 photos, {_queue.Still.Length} bytes, 0 ms. Age of the newest: 600 ms."));
        Assert.That(lines[^1], Is.EqualTo(
            "One read of the Eye's queue: 0 photos, 0 bytes, 0 ms. Age of the newest: none came."));
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _stop.Cancel();
        _stop.Dispose();
    }

    /// <summary>An earlier movement with one photo, so the Eye's start and a number of it are known.</summary>
    private async Task ReadOneBeforeAsync()
    {
        using var enough = new CancellationTokenSource();
        var run = Task.Run(() => _stream.RunAsync(BeginMovement(), enough.Token, _stop.Token));
        await _queue.PassAsync(1, () => _queue.Take());
        await enough.CancelAsync();
        while (!run.IsCompleted)
        {
            if (_clock.Runs(HalfSecond)) _clock.Advance(HalfSecond);
            await Task.Delay(2);
        }

        Assert.That(Places(), Is.EqualTo("1"));
        _heard.Clear();
        _queue.Sent.Clear();
    }

    /// <summary>The Eye takes this many photos, each so long after the one before.</summary>
    private void TakeEach(int photos, TimeSpan apart)
    {
        for (var photo = 0; photo < photos; photo++)
        {
            _clock.Advance(apart);
            _queue.Take();
        }
    }

    /// <summary>Something moves a moment after the last photo.</summary>
    private StreamRun BeginMovement()
    {
        _clock.Advance(TimeSpan.FromMilliseconds(100));
        return new StreamRun(_ => Task.FromResult<StreamTrouble?>(null), part =>
        {
            _heard.Enqueue(part);
            return Task.CompletedTask;
        }, passed => Interlocked.Add(ref _passedOver, passed), _ => { }, _clock.GetTimestamp(), QuietChanges: 0);
    }

    /// <summary>Follows the movement for this many half seconds.</summary>
    private Task FollowAsync(StreamRun run, int halfSeconds)
    {
        _ = Task.Run(() => _stream.RunAsync(run, CancellationToken.None, _stop.Token));
        return _queue.PassAsync(halfSeconds);
    }

    private string Places() => string.Join(' ', _heard.Select(part => part.Number.Place));
}
