using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Camera.Borrowing;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Health.Reporting;

namespace Nagwag.Devices.Service.Tests.Camera.Borrowing;

/// <summary>
/// A camera borrowed for a photo with settings of its own is called back by every job that comes first, and by no
/// other, and while such a job waits nobody borrows it. The clock moves only when a test moves it.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class BorrowedCameraTests : IDisposable
{
    private const string TakingAPicture = "The camera is taking a picture. Ask again once it has taken it.";
    private const string ReadingTheScene =
        "The camera is judging how light the scene is. Ask again once it has finished.";
    private const string Turning =
        "The camera is still turning to pan 10 and tilt 0 degrees. Ask again once it has stopped.";
    private const string SomebodyWaits =
        "Other work that comes first needs the camera, so this picture wasn't taken. Nothing is broken.\n" +
        "Ask once more in a few seconds; if the camera is still needed, stop asking and say so.";

    /// <summary>The longest an ordinary picture may wait.</summary>
    private static readonly TimeSpan Longest = TimeSpan.FromSeconds(3);

    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    /// <summary>How long a test waits, in real time, for what must come.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private readonly WatchedClock _clock = new();
    private readonly CameraStates _states;
    private readonly CameraWork _work;

    /// <summary>A free camera of this test's own.</summary>
    public BorrowedCameraTests()
    {
        _states = new CameraStates(_clock);
        _work = new CameraWork(_states, _clock);
    }

    /// <summary>What the controller and a trial take the camera for.</summary>
    private static IEnumerable<TestCaseData> JobsThatComeFirst()
    {
        yield return new TestCaseData(CameraJob.AimAt(new AimAngles(10, 0)), Turning).SetArgDisplayNames("a turn");
        yield return new TestCaseData(CameraJob.ReadScene, ReadingTheScene).SetArgDisplayNames("a light reading");
        yield return new TestCaseData(CameraJob.Capture, TakingAPicture).SetArgDisplayNames("a trial");
    }

    /// <summary>The state's lease goes with it.</summary>
    public void Dispose() => _states.Dispose();

    /// <summary>
    /// A borrowed photo that won't stop keeps an ordinary one waiting for three seconds from its own asking, to the
    /// tick. Then it is refused as busy, and once the camera is back the next one has it.
    /// </summary>
    [Test]
    public async Task AnOrdinaryPicture_WaitsThreeSecondsAtMost()
    {
        using var borrowed = Borrow();
        _clock.Advance(TimeSpan.FromSeconds(2));
        var taking = TakeAsync();
        Assert.That(await _clock.NextTimerMadeAsync(Patience), Is.True, "it waits");

        _clock.Advance(Longest - Tick);
        await WaitAMomentAsync();
        Assert.That(taking.IsCompleted, Is.False, "a tick before");

        _clock.Advance(Tick);
        Assert.That(await taking.WaitAsync(Patience), Is.EqualTo(Busy(TakingAPicture)));
        _work.Free();
        Assert.That(await TakeAsync().WaitAsync(Patience), Is.Null);
    }

    /// <summary>
    /// The Eye's own turn, its light reading and a trial call a borrowed photo off, and wait for its end however long
    /// that takes.
    /// </summary>
    [TestCaseSource(nameof(JobsThatComeFirst))]
    public async Task TheEyesOwnJob_CallsItOff_AndWaitsPastThreeSeconds(CameraJob job, string _)
    {
        using var borrowed = Borrow();

        var taking = _work.TakeWhenFreeAsync(job, _states.Ticket, CancellationToken.None);
        Assert.That(() => borrowed.Token.IsCancellationRequested, Is.True.After(5000, 10), "called off");
        _clock.Advance(Longest + Tick);
        _clock.Advance(TimeSpan.FromMinutes(1));
        await WaitAMomentAsync();
        Assert.That(taking.IsCompleted, Is.False);

        _work.Free();
        (await taking.WaitAsync(Patience)).Dispose();
    }

    /// <summary>During any job that isn't borrowed, an ordinary picture is refused at once, in its words.</summary>
    [TestCaseSource(nameof(JobsThatComeFirst))]
    public async Task DuringAnotherJob_AnOrdinaryPictureIsRefusedAtOnce(CameraJob job, string words)
    {
        using var joined = await _work.TakeWhenFreeAsync(job, _states.Ticket, CancellationToken.None);

        var taking = TakeAsync();

        Assert.That(taking.IsCompletedSuccessfully, Is.True);
        Assert.That(await taking, Is.EqualTo(Busy(words)));
        Assert.That(joined.IsCancellationRequested, Is.False);
    }

    /// <summary>During any job, a borrowed one too, nobody borrows the camera, and the job goes on.</summary>
    [TestCaseSource(nameof(JobsThatComeFirst))]
    public async Task DuringAnotherJob_NobodyBorrowsTheCamera(CameraJob job, string words)
    {
        using (await _work.TakeWhenFreeAsync(job, _states.Ticket, CancellationToken.None))
            Assert.That(TryBorrow(), Is.EqualTo(Busy(words)));
        _work.Free();

        using var borrowed = Borrow();
        Assert.That(TryBorrow(), Is.EqualTo(Busy(TakingAPicture)), "a borrowed photo");
        Assert.That(borrowed.HasGivenWay, Is.False);
    }

    /// <summary>A caller's turn of the head is refused during a borrowed photo, which goes on.</summary>
    [Test]
    public void ACallersTurn_NeverCallsABorrowedPhotoOff()
    {
        using var borrowed = Borrow();

        _work.TryTake(CameraJob.Move(AimAxis.Pan, 5), _states.Ticket, CancellationToken.None, out _, out var refusal);

        Assert.That(refusal, Is.EqualTo(Busy(TakingAPicture)));
        Assert.That(borrowed.HasGivenWay, Is.False);
    }

    /// <summary>
    /// While an ordinary picture, the Eye's own job or a trial waits, nobody else borrows the camera, not even in the
    /// moment it is free, and they hear why. Once the one who waited has it, today's words are back.
    /// </summary>
    [Test]
    public async Task WhileSomebodyWaits_NobodyBorrowsTheCamera([Values] bool isThePicture)
    {
        using var borrowed = Borrow();
        Task taking = isThePicture
            ? TakeAsync()
            : _work.TakeWhenFreeAsync(CameraJob.Capture, _states.Ticket, CancellationToken.None);

        var during = TryBorrow();
        var asItCameFree = FreeAndTryBorrow();
        await taking.WaitAsync(Patience);
        var afterwards = TryBorrow();
        _work.Free();

        Assert.Multiple(() =>
        {
            Assert.That(during, Is.EqualTo(Busy(SomebodyWaits)), "during the first");
            Assert.That(asItCameFree, Is.EqualTo(Busy(SomebodyWaits)), "in the moment it was free");
            Assert.That(afterwards, Is.EqualTo(Busy(TakingAPicture)), "once the camera was taken");
            Assert.That(TryBorrow(), Is.Null, "once it was free again");
        });
    }

    /// <summary>Whoever waited and left takes nothing, and keeps nobody from borrowing the camera afterwards.</summary>
    [Test]
    public async Task OnceTheOneWhoWaitedLeft_TheCameraIsLentAgain()
    {
        using var borrowed = Borrow();
        using var caller = new CancellationTokenSource();
        Task taking = _work.TakeForPictureAsync(_states.Ticket, caller.Token);
        Assert.That(await _clock.NextTimerMadeAsync(Patience), Is.True, "it waits");

        await caller.CancelAsync();
        await taking.WaitAsync(Patience).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

        Assert.That(taking.IsCanceled, Is.True);
        Assert.That(TryBorrow(), Is.EqualTo(Busy(TakingAPicture)), "the first one still has it");
        _work.Free();
        Assert.That(TryBorrow(), Is.Null);
    }

    /// <summary>
    /// An ordinary picture refused after its three seconds has five to come back in, and nobody borrows the camera
    /// meanwhile. When it never comes, the camera is lent again by itself.
    /// </summary>
    [Test]
    public async Task OnceOneWasRefusedAsBusy_NobodyBorrowsTheCamera_UntilItCouldComeBack([Values] bool itComes)
    {
        using var borrowed = Borrow();
        var taking = TakeAsync();
        Assert.That(await _clock.NextTimerMadeAsync(Patience), Is.True, "it waits");
        _clock.Advance(Longest);
        Assert.That(await taking.WaitAsync(Patience), Is.EqualTo(Busy(TakingAPicture)));

        Assert.That(TryBorrow(), Is.EqualTo(Busy(SomebodyWaits)), "while the first one still has it");
        _work.Free();
        _clock.Advance(TimeSpan.FromSeconds(5) - Tick);
        Assert.That(TryBorrow(), Is.EqualTo(Busy(SomebodyWaits)), "a tick before");

        if (itComes)
        {
            Assert.That(await TakeAsync().WaitAsync(Patience), Is.Null);
            _work.Free();
        }

        _clock.Advance(Tick);
        Assert.That(TryBorrow(), Is.Null, "once its time was up");
    }

    /// <summary>
    /// One ordinary picture was told to come back in ten seconds. Another, refused as busy just after it, has less time
    /// and takes none of the first one's.
    /// </summary>
    [Test]
    public async Task ALaterRefusal_NeverShortensAnEarlierOnesTime()
    {
        Assert.That(await TakeAsync().WaitAsync(Patience), Is.Null);
        _work.KeepForReturnAfter(TimeSpan.FromSeconds(10));
        Assert.That(await TakeAsync().WaitAsync(Patience), Is.EqualTo(Busy(TakingAPicture)));
        _work.Free();

        _clock.Advance(TimeSpan.FromSeconds(15) - Tick);
        Assert.That(TryBorrow(), Is.EqualTo(Busy(SomebodyWaits)));
        _clock.Advance(Tick);
        Assert.That(TryBorrow(), Is.Null);
    }

    /// <summary>
    /// The state changes while an ordinary picture waits. It ends as its state's end, which the gate knows by its
    /// ticket, and takes nothing, so the new state's own job gets the camera.
    /// </summary>
    [Test]
    public async Task TheStateChangesWhileItWaits_ItTakesNothing()
    {
        using var borrowed = Borrow();
        var ticket = _states.Ticket;
        var taking = _work.TakeForPictureAsync(ticket, CancellationToken.None);

        _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);
        var ended = Assert.CatchAsync(() => taking.WaitAsync(Patience));
        _work.Free();
        var next = _work.TakeWhenFreeAsync(CameraJob.ReadScene, _states.Ticket, CancellationToken.None);

        Assert.That(ended, Is.InstanceOf<OperationCanceledException>());
        Assert.That(ticket.IsEndedBy(ended!), Is.True);
        (await next.WaitAsync(Patience)).Dispose();
    }

    /// <summary>
    /// Whatever hears the call-off can ask for the state from another thread, and gets its answer, since nothing is
    /// held while it is sent.
    /// </summary>
    [Test]
    public async Task TheCallOff_IsSentWithNothingHeld()
    {
        using var borrowed = Borrow();
        var answered = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var heard = borrowed.Token.Register(() =>
            answered.TrySetResult(Task.Run(() => _states.Current).Wait(TimeSpan.FromSeconds(1))));

        var taking = Task.Run(TakeAsync);

        Assert.That(await answered.Task.WaitAsync(Patience), Is.True);
        _work.Free();
        await taking.WaitAsync(Patience);
    }

    /// <summary>A short real wait before a test says that nothing came, never a wait for what must come.</summary>
    private static Task WaitAMomentAsync() => Task.Delay(TimeSpan.FromMilliseconds(100));

    /// <summary>An ordinary picture asks for the camera, under the state now.</summary>
    private Task<CameraWork.Refusal?> TakeAsync() =>
        _work.TakeForPictureAsync(_states.Ticket, CancellationToken.None);

    /// <summary>Borrows the free camera, under the state now.</summary>
    private BorrowedCamera Borrow()
    {
        _work.TryBorrow(_states.Ticket, CancellationToken.None, out var borrowed, out _);
        Assert.That(borrowed, Is.Not.Null, "the camera was free");
        return borrowed!;
    }

    /// <summary>Asks to borrow the camera, and gives why not, or nothing when it was lent.</summary>
    private CameraWork.Refusal? TryBorrow()
    {
        _work.TryBorrow(_states.Ticket, CancellationToken.None, out var borrowed, out var refusal);
        borrowed?.Dispose();
        return refusal;
    }

    /// <summary>Frees the camera and asks to borrow it before whoever waits can come for it.</summary>
    private CameraWork.Refusal? FreeAndTryBorrow()
    {
        // The gate is this thread's own meanwhile, so the camera is free and nobody else can take it.
        using var held = _states.Hold();
        _work.Free();
        return TryBorrow();
    }

    /// <summary>A refusal in these words because the camera is at work, which its code says too.</summary>
    private static CameraWork.Refusal Busy(string words) => new(words, ToolRefusal.CameraBusy);
}
