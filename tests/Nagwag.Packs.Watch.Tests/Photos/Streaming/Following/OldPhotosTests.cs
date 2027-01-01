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
    /// The camera closed half a minute before it moved, so nothing was taken since but what the opening missed. At most
    /// one read of the queue brings old photos then, and the movement's own all come.
    /// </summary>
    [TestCase(0, "21")]
    [TestCase(2, "20 21")]
    [TestCase(8, "18 19 20 21")]
    public async Task AfterAPause_AtMostOneReadHasOldPhotos(int missed, string old)
    {
        await ReadOneBeforeAsync();
        TakeEach(20, HalfSecond);
        _clock.Advance(TimeSpan.FromSeconds(30));
        var run = BeginMovement();
        _clock.Advance(TimeSpan.FromSeconds(3.2));
        if (missed > 0) _queue.Miss(missed, GapReason.CameraOpening);
        _ = Task.Run(() => _stream.RunAsync(run, CancellationToken.None, _stop.Token));
        await _queue.PassAsync(4, () => _queue.Take());

        Assert.Multiple(() =>
        {
            Assert.That(Places(), Is.EqualTo(string.Join(' ', Enumerable.Range(22 + missed, 4))));
            Assert.That(string.Join(' ', _queue.Sent.Where(place => place < 22)), Is.EqualTo(old));
            Assert.That(_passedOver, Is.EqualTo(20 + missed));
        });
    }

    /// <summary>A camera that is still open goes on taking photos, so the first read goes back that far.</summary>
    [Test]
    public async Task AnOpenCamera_LosesNoPhoto()
    {
        await ReadOneBeforeAsync();
        TakeEach(10, HalfSecond);
        var run = BeginMovement();
        TakeEach(4, HalfSecond);
        await FollowAsync(run, 2);

        Assert.That((Places(), string.Join(' ', _queue.Sent), _passedOver),
            Is.EqualTo(("12 13 14 15", "7 8 9 10 11 12 13 14 15", 10)));
    }

    /// <summary>
    /// Another program had the camera open though the watch's own asks had run out, and no photo is skipped. A program
    /// that just started reads the oldest ones first, since it doesn't know the Eye's start yet.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task ACameraAnotherProgramHadOpen_LosesNoPhoto(bool hasReadBefore)
    {
        if (hasReadBefore) await ReadOneBeforeAsync();
        else _queue.Miss(1, GapReason.CameraOpening);
        TakeEach(20, HalfSecond);
        var run = BeginMovement();
        TakeEach(7, HalfSecond);
        await FollowAsync(run, 2);

        Assert.Multiple(() =>
        {
            Assert.That(Places(), Is.EqualTo("22 23 24 25 26 27 28"));
            Assert.That(_queue.Sent, Has.None.InRange(5, 20));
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

    /// <summary>
    /// Each read has a line in the log: its photos, their bytes, its time, the newest one's age, and whether the camera
    /// was open when it moved.
    /// </summary>
    [TestCase(0, "open")]
    [TestCase(30, "closed")]
    public async Task EachRead_HasItsLine(int pause, string camera)
    {
        await ReadOneBeforeAsync();
        var before = _queue.Reads;
        _clock.Advance(TimeSpan.FromSeconds(pause));
        TakeEach(1, HalfSecond);
        _clock.Advance(HalfSecond);
        await FollowAsync(BeginMovement(), 1);

        var lines = _log.Lines.Select(line => line.Text).ToList();
        Assert.That(lines, Has.Count.EqualTo(_queue.Reads));
        Assert.That(lines.Skip(before), Has.One.EqualTo(
            $"One read of the Eye's queue: 1 photos, {_queue.Still.Length} bytes, 0 ms. Age of the newest: 600 ms. " +
            $"The camera was {camera} when it moved."));
        Assert.That(lines[^1], Is.EqualTo("One read of the Eye's queue: 0 photos, 0 bytes, 0 ms. Age of the newest: " +
                                          $"none came. The camera was {camera} when it moved."));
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
