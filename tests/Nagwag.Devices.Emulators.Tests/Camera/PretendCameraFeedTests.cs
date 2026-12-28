using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Emulators.Tests.Camera;

/// <summary>
/// The pretend open camera gives a picture every half second with the time it was taken, and a test can break it in
/// every way the real one may break, each shown as itself. All of it runs on a clock the test moves.
/// </summary>
public sealed class PretendCameraFeedTests
{
    private static readonly TimeSpan HalfASecond = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan AMoment = TimeSpan.FromMilliseconds(1);

    /// <summary>How long a read that should end may take on the machine's own clock before the test gives up.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private FakeTimeProvider _clock;
    private PretendCameraFeedPort _port;
    private PretendCameraFeed _feed;

    /// <summary>Opens a feed on a clock that stands still.</summary>
    [SetUp]
    public async Task OpenAsync()
    {
        _clock = new FakeTimeProvider();
        _port = new PretendCameraFeedPort(_clock);
        await _port.OpenAsync(CancellationToken.None);
        _feed = await _port.OpenedAsync(1);
    }

    /// <summary>Closes the feed the test ran on.</summary>
    [TearDown]
    public async Task CloseAsync() => await _feed.DisposeAsync();

    /// <summary>
    /// Three pictures come, each half a second after the one before and not a moment sooner, whole, and with the count
    /// of the moment it was taken.
    /// </summary>
    [Test]
    public async Task AFeed_GivesAPictureEveryHalfSecond_EachWithItsTime()
    {
        for (var number = 1; number <= 3; number++)
        {
            var read = _feed.ReadAsync(CancellationToken.None);
            _clock.Advance(HalfASecond - AMoment);
            bool early = read.IsCompleted;
            _clock.Advance(AMoment);
            var picture = await read.WaitAsync(Patience);

            Assert.Multiple(() =>
            {
                Assert.That(early, Is.False, $"picture {number} came early");
                Assert.That(picture.SensorTimestamp, Is.EqualTo(_clock.GetTimestamp()),
                    $"the time of picture {number}");
                Assert.That(picture.Jpeg, Is.Not.Empty);
                Assert.That(picture.Jpeg.Take(2), Is.EqualTo(new byte[] { 0xFF, 0xD8 }));
                Assert.That(picture.Jpeg.TakeLast(2), Is.EqualTo(new byte[] { 0xFF, 0xD9 }));
            });
        }
    }

    /// <summary>
    /// Pictures nobody read in time wait in their order, each with the moment it was taken and not the moment it was
    /// read, and each in bytes of its own.
    /// </summary>
    [Test]
    public async Task PicturesReadLate_KeepTheirOrder_TheirTimesAndTheirBytes()
    {
        long opened = _clock.GetTimestamp();
        _clock.Advance(TimeSpan.FromSeconds(1));

        var first = await ReadAsync();
        Array.Clear(first.Jpeg);
        var second = await ReadAsync();

        Assert.Multiple(() =>
        {
            Assert.That(_clock.GetElapsedTime(opened, first.SensorTimestamp), Is.EqualTo(HalfASecond));
            Assert.That(_clock.GetElapsedTime(opened, second.SensorTimestamp), Is.EqualTo(2 * HalfASecond));
            Assert.That(second.Jpeg, Has.Some.Not.Zero);
        });
    }

    /// <summary>
    /// A timer that comes a little early, as the machine's own may, sends a picture taken now and never later than now,
    /// and the next ones keep the feed's own pace.
    /// </summary>
    [Test]
    public async Task ATimerThatComesEarly_SendsNoPictureFromTheFuture()
    {
        var clock = new EarlyClock();
        await using var feed = await new PretendCameraFeedPort(clock).OpenAsync(CancellationToken.None);
        long opened = clock.GetTimestamp();

        List<TimeSpan> taken = [];
        for (var number = 1; number <= 2; number++)
        {
            clock.Advance(number == 1 ? HalfASecond - EarlyClock.Early : HalfASecond);
            var picture = await feed.ReadAsync(CancellationToken.None).WaitAsync(Patience);
            taken.Add(clock.GetElapsedTime(opened, picture.SensorTimestamp));
        }

        Assert.That(taken, Is.EqualTo(new[] { HalfASecond - EarlyClock.Early, 2 * HalfASecond - EarlyClock.Early }));
    }

    /// <summary>
    /// Too big, broken, without its time, dead and refusing to end each give their own cause, and no two of them the
    /// same one.
    /// </summary>
    [Test]
    public async Task EachFault_ShowsAsItsOwnCause()
    {
        var oversized = await CauseAfterAsync(feed => feed.SendOversized());
        var broken = await CauseAfterAsync(feed => feed.SendBroken());
        var timeless = await CauseAfterAsync(feed => feed.SendWithoutTime());
        var dead = await CauseAfterAsync(feed => feed.Die());
        _feed.RefuseToEnd();
        await _feed.DisposeAsync();
        var refusing = await CauseOfAsync(_port.OpenAsync(CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(oversized, Is.EqualTo(CameraCause.JpegOversized));
            Assert.That(broken, Is.EqualTo(CameraCause.JpegInvalid));
            Assert.That(timeless, Is.EqualTo(CameraCause.TimeInvalid));
            Assert.That(dead, Is.EqualTo(CameraCause.ExitFailed));
            Assert.That(refusing, Is.EqualTo(CameraCause.Unreapable));
        });
    }

    /// <summary>
    /// A read already waiting hears of the fault at once, and every read after it hears that same first fault, whatever
    /// else goes wrong and with no picture sent after it.
    /// </summary>
    [Test]
    public async Task AFault_EndsAWaitingRead_AndEveryReadAfterIt()
    {
        var waiting = _feed.ReadAsync(CancellationToken.None);
        _feed.Die();
        var heard = await CauseOfAsync(waiting);
        _feed.SendBroken();
        _clock.Advance(TimeSpan.FromMinutes(1));

        var after = await CauseOfAsync(_feed.ReadAsync(CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(heard, Is.EqualTo(CameraCause.ExitFailed));
            Assert.That(after, Is.EqualTo(CameraCause.ExitFailed));
        });
    }

    /// <summary>A picture sent before the fault is still given, and the fault comes after it.</summary>
    [Test]
    public async Task APictureSentBeforeAFault_IsGivenFirst()
    {
        _clock.Advance(HalfASecond);
        long taken = _clock.GetTimestamp();
        _feed.SendBroken();

        var picture = await ReadAsync();
        var cause = await CauseOfAsync(_feed.ReadAsync(CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(picture.SensorTimestamp, Is.EqualTo(taken));
            Assert.That(cause, Is.EqualTo(CameraCause.JpegInvalid));
        });
    }

    /// <summary>
    /// Gone quiet, a feed neither gives a picture nor fails, however long it is waited for, and a read called off ends
    /// as that and nothing worse.
    /// </summary>
    [Test]
    public async Task AQuietFeed_KeepsAReadWaiting_UntilItIsCalledOff()
    {
        using var callOff = new CancellationTokenSource();
        _feed.GoQuiet();
        var read = _feed.ReadAsync(callOff.Token);
        _clock.Advance(TimeSpan.FromHours(1));
        bool endedByItself = read.IsCompleted;

        await callOff.CancelAsync();

        Assert.Multiple(() =>
        {
            Assert.That(endedByItself, Is.False);
            Assert.That(() => read.WaitAsync(Patience), Throws.InstanceOf<OperationCanceledException>());
        });
    }

    /// <summary>A read called off ends only its own wait, and the next read gets the picture it waited for.</summary>
    [Test]
    public async Task AReadCalledOff_LosesNoPicture()
    {
        using var callOff = new CancellationTokenSource();
        var given = _feed.ReadAsync(callOff.Token);
        await callOff.CancelAsync();
        _clock.Advance(HalfASecond);

        var next = await ReadAsync();

        Assert.Multiple(() =>
        {
            Assert.That(() => given.WaitAsync(Patience), Throws.InstanceOf<OperationCanceledException>());
            Assert.That(next.SensorTimestamp, Is.EqualTo(_clock.GetTimestamp()));
        });
    }

    /// <summary>
    /// Sent too fast, every picture still comes, none of them a failure, each a hundredth of a second after the last.
    /// </summary>
    [Test]
    public async Task AFeedThatSendsTooFast_GivesEveryPicture_AndFailsNone()
    {
        var pace = TimeSpan.FromMilliseconds(10);
        long from = _clock.GetTimestamp();
        _feed.SendEvery(pace);
        _clock.Advance(TimeSpan.FromSeconds(1));

        List<TimeSpan> taken = [];
        for (var number = 1; number <= 100; number++)
            taken.Add(_clock.GetElapsedTime(from, (await ReadAsync()).SensorTimestamp));
        var after = _feed.ReadAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(taken, Is.EqualTo(Enumerable.Range(1, 100).Select(number => number * pace)));
            Assert.That(after.IsCompleted, Is.False);
        });
        await _feed.DisposeAsync();
        Assert.That(() => after.WaitAsync(Patience), Throws.InstanceOf<ObjectDisposedException>());
    }

    /// <summary>
    /// A picture sent by hand comes at once, saying it was taken when the test says so, long ago or later than now, and
    /// the feed's own pace goes on beside it.
    /// </summary>
    [Test]
    public async Task APictureSentByHand_SaysItWasTakenWhenTheTestSays()
    {
        _clock.Advance(HalfASecond / 2);
        long now = _clock.GetTimestamp();
        _feed.SendTakenAt(now - 1);
        _feed.SendTakenAt(now + 1);
        var byHand = new[] { await ReadAsync(), await ReadAsync() };

        _clock.Advance(HalfASecond / 2);
        var paced = await ReadAsync();

        Assert.Multiple(() =>
        {
            Assert.That(byHand.Select(picture => picture.SensorTimestamp), Is.EqualTo(new[] { now - 1, now + 1 }));
            Assert.That(byHand.Select(picture => picture.Jpeg), Has.All.Not.Empty);
            Assert.That(paced.SensorTimestamp, Is.EqualTo(_clock.GetTimestamp()));
        });
    }

    /// <summary>
    /// A test can see how many pictures were sent, its own by hand among them, read or not, and a fault adds none.
    /// </summary>
    [Test]
    public async Task ThePicturesSent_AreCounted_ReadOrNot()
    {
        int before = _feed.PicturesSent;
        _clock.Advance(HalfASecond * 2);
        _feed.SendTakenAt(_clock.GetTimestamp());
        int unread = _feed.PicturesSent;
        await ReadAsync();
        _feed.Die();

        Assert.That((before, unread, _feed.PicturesSent), Is.EqualTo((0, 3, 3)));
    }

    /// <summary>A failed feed sends nothing more, by hand neither.</summary>
    [Test]
    public async Task APictureSentByHandAfterAFault_NeverComes()
    {
        _feed.Die();
        _feed.SendTakenAt(_clock.GetTimestamp());

        Assert.That(await CauseOfAsync(_feed.ReadAsync(CancellationToken.None)), Is.EqualTo(CameraCause.ExitFailed));
    }

    /// <summary>A pace of nothing at all is refused, since no camera sends without any time between.</summary>
    [Test]
    public void APaceOfNothing_IsRefused() =>
        Assert.That(() => _feed.SendEvery(TimeSpan.Zero), Throws.InstanceOf<ArgumentOutOfRangeException>());

    /// <summary>A program that ends when its feed is closed isn't held, and the next open gives a new feed.</summary>
    [Test]
    public async Task AFeedThatEnds_LetsTheNextOneOpen()
    {
        await _feed.DisposeAsync();
        bool held = _port.HoldsAChild;

        await using var next = await _port.OpenAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(held, Is.False);
            Assert.That(next, Is.Not.SameAs(_feed));
            Assert.That(() => _feed.ReadAsync(CancellationToken.None), Throws.InstanceOf<ObjectDisposedException>());
        });
    }

    /// <summary>
    /// A program that refuses to end is held from the moment its feed is closed, not before, and while it is held no
    /// other one starts.
    /// </summary>
    [Test]
    public async Task AFeedThatRefusesToEnd_IsHeldOnceClosed_AndNoOtherOpens()
    {
        _feed.RefuseToEnd();
        bool whileOpen = _port.HoldsAChild;

        await _feed.DisposeAsync();
        await CauseOfAsync(_port.OpenAsync(CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(whileOpen, Is.False);
            Assert.That(_port.HoldsAChild, Is.True);
            Assert.That(_port.OpenedAsync(2).IsCompleted, Is.False);
        });
    }

    /// <summary>A program that refused to end and goes after all is held no more, and the next one opens.</summary>
    [Test]
    public async Task AFeedThatEndsAtLast_IsHeldNoMore_AndTheNextOneOpens()
    {
        _feed.RefuseToEnd();
        await _feed.DisposeAsync();

        _feed.EndAtLast();
        var opening = await CauseOfAsync(_port.OpenAsync(CancellationToken.None));

        Assert.That(_port.HoldsAChild, Is.False);
        Assert.That(opening, Is.Null);
    }

    /// <summary>An open already called off starts no program.</summary>
    [Test]
    public void AnOpenAlreadyCalledOff_StartsNothing()
    {
        var open = _port.OpenAsync(new CancellationToken(canceled: true));

        Assert.Multiple(() =>
        {
            Assert.That(open.IsCanceled, Is.True);
            Assert.That(_port.OpenedAsync(2).IsCompleted, Is.False);
        });
    }

    /// <summary>The next picture, given up on after a while so a broken feed can't hang the test.</summary>
    private Task<FeedPicture> ReadAsync() => _feed.ReadAsync(CancellationToken.None).WaitAsync(Patience);

    /// <summary>Why a fresh feed's read fails once this fault is made, or none when a picture comes.</summary>
    private static async Task<CameraCause?> CauseAfterAsync(Action<PretendCameraFeed> fault)
    {
        var port = new PretendCameraFeedPort(new FakeTimeProvider());
        await using var opened = await port.OpenAsync(CancellationToken.None);
        fault(await port.OpenedAsync(1));
        return await CauseOfAsync(opened.ReadAsync(CancellationToken.None));
    }

    /// <summary>Why this failed, or none when it came back.</summary>
    private static async Task<CameraCause?> CauseOfAsync(Task work)
    {
        try
        {
            await work.WaitAsync(Patience);
            return null;
        }
        catch (CaptureFailedException failed)
        {
            return failed.Cause;
        }
    }

    /// <summary>A clock the test moves, each of whose timers first comes a little before its time.</summary>
    private sealed class EarlyClock : FakeTimeProvider
    {
        /// <summary>How early, near the most seen of .NET's own timers on Linux.</summary>
        public static readonly TimeSpan Early = TimeSpan.FromMilliseconds(5);

        /// <inheritdoc />
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) =>
            base.CreateTimer(callback, state, dueTime - Early, period);
    }
}
