using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Devices.Emulators.Tests.Clocks;

/// <summary>
/// The pump moves a test's clock no further than a call needs and never ahead of the loop, and a call that doesn't end
/// fails by its name. It runs over a mount with no head, which does exactly what each test says.
/// </summary>
public sealed class ClockPumpTests
{
    /// <summary>How long one pass of the loop is, on the test's clock.</summary>
    private static readonly TimeSpan Pass = TimeSpan.FromMilliseconds(50);

    /// <summary>How much of the test's time an aim is given.</summary>
    private static readonly TimeSpan Bound = Pass * 6;

    /// <summary>The most real time the pump waits, and a test for the pump, far past what either needs.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    /// <summary>A patience for a pump that must run out of it.</summary>
    private static readonly TimeSpan Short = TimeSpan.FromSeconds(1);

    private static readonly AimAngles Asked = new(30, 10);

    private FakeTimeProvider _clock = null!;

    /// <summary>A clock that stands still.</summary>
    [SetUp]
    public void SetTheClock() => _clock = new FakeTimeProvider();

    /// <summary>A call that ends in its third pass has the clock moved by three, and by no more.</summary>
    [Test]
    public async Task ACallThatEndsInItsThirdPass_MovesTheClockByThree()
    {
        using var mount = new ScriptedMount(_clock, Pass) { LandsInPass = 3 };

        Assert.That(await FailureOfAsync(Pumped(mount, Patience).AimAtAsync(Asked, default)), Is.Null);
        Assert.That(Moved, Is.EqualTo(Pass * 3));
        Assert.That(mount.Aim, Is.EqualTo(Asked));
    }

    /// <summary>
    /// A call that never ends fails the test by its name, once its time on the clock is spent. The clock stands there.
    /// </summary>
    [Test]
    public async Task ACallThatNeverEnds_FailsByItsName_WithTheClockAtItsBound()
    {
        using var mount = new ScriptedMount(_clock, Pass);

        var failure = await FailureOfAsync(Pumped(mount, Short).AimAtAsync(Asked, default));

        Assert.That(failure, Is.InstanceOf<AssertionException>());
        Assert.That(failure!.Message, Does.Contain("The aim at pan 30 and tilt 10 hadn't ended"));
        Assert.That(Moved, Is.EqualTo(Bound));
    }

    /// <summary>An aim the mount refuses at once is refused just so, and the clock doesn't move.</summary>
    [Test]
    public async Task AnAimRefusedAtOnce_MovesNoTime()
    {
        using var mount = new ScriptedMount(_clock, Pass);
        var pumped = Pumped(mount, Patience);

        var cancelled = await FailureOfAsync(pumped.AimAtAsync(Asked, new CancellationToken(canceled: true)));
        var past = await FailureOfAsync(pumped.AimAtAsync(new AimAngles(36, 0), default));

        Assert.That(cancelled, Is.InstanceOf<OperationCanceledException>());
        Assert.That(past, Is.InstanceOf<ArgumentOutOfRangeException>());
        Assert.That(Moved, Is.EqualTo(TimeSpan.Zero));
    }

    /// <summary>
    /// While the loop is held up in a pass, however long in real time, the clock waits for it. The call then lands.
    /// </summary>
    [Test]
    public async Task ASlowLoop_IsWaitedFor()
    {
        using var mount = new ScriptedMount(_clock, Pass)
        {
            LandsInPass = 3,
            HoldsPass = 2
        };

        var aim = Pumped(mount, Patience).AimAtAsync(Asked, default);
        await Task.WhenAny(mount.Held, Task.Delay(Patience));
        Assert.That(mount.Held.IsCompleted, Is.True, "The loop never came to its second pass.");
        await Task.Delay(200);
        Assert.That(Moved, Is.EqualTo(Pass * 2), "while the loop was held");

        mount.LetGo();
        Assert.That(await FailureOfAsync(aim), Is.Null);
        Assert.That(Moved, Is.EqualTo(Pass * 3));
    }

    /// <summary>
    /// A call that is slow to say it has ended still lands: with its time on the clock spent, it is given real time.
    /// </summary>
    [Test]
    public async Task ACallSlowToSayItHasEnded_StillLands()
    {
        using var mount = new ScriptedMount(_clock, Pass);

        var aim = Pumped(mount, Patience).AimAtAsync(Asked, default);
        Assert.That(() => Moved, Is.EqualTo(Bound).After(Patience.Seconds).Seconds.PollEvery(1).MilliSeconds);
        await Task.Delay(200);
        mount.Land();

        Assert.That(await FailureOfAsync(aim), Is.Null);
        Assert.That(Moved, Is.EqualTo(Bound), "once it landed");
    }

    /// <summary>
    /// A loop that stops reading fails the test by the call's name, saying so, and the clock isn't moved past it.
    /// </summary>
    [Test]
    public async Task ALoopThatDies_FailsTheCallByItsName()
    {
        using var mount = new ScriptedMount(_clock, Pass) { DiesAfterPass = 2 };

        var failure = await FailureOfAsync(Pumped(mount, Short).AimAtAsync(Asked, default));

        Assert.That(failure, Is.InstanceOf<AssertionException>());
        Assert.That(failure!.Message, Does.Contain("The aim at pan 30 and tilt 10: the loop stopped reading"));
        Assert.That(Moved, Is.EqualTo(Pass * 3));
    }

    /// <summary>
    /// The pump never needs its caller's own thread to go on. So a test that blocks that thread until the call ends, as
    /// one that expects a failure does, isn't stuck for good.
    /// </summary>
    [Test]
    public async Task ThePump_NeverGoesBackToItsCallersThread()
    {
        using var mount = new ScriptedMount(_clock, Pass)
        {
            LandsInPass = 3,
            HoldsPass = 1
        };
        var before = SynchronizationContext.Current;
        var callers = new CountingContext();

        // Held in its first pass, so the pump has to wait while it is still on this thread.
        SynchronizationContext.SetSynchronizationContext(callers);
        var aim = Pumped(mount, Patience).AimAtAsync(Asked, default);
        SynchronizationContext.SetSynchronizationContext(before);
        mount.LetGo();

        Assert.That(await FailureOfAsync(aim), Is.Null);
        Assert.That(callers.Posts, Is.Zero);
    }

    /// <summary>How far the clock has been moved.</summary>
    private TimeSpan Moved => _clock.GetUtcNow() - _clock.Start;

    /// <summary>This mount, with a pump of this patience to move the clock for it.</summary>
    private PumpedMount Pumped(ScriptedMount mount, TimeSpan patience) =>
        new(mount, new ClockPump(_clock, Pass, () => mount.AnsweredReads, patience), Bound);

    /// <summary>What this call failed with, or none. One that never ends fails the test.</summary>
    private static async Task<Exception?> FailureOfAsync(Task call)
    {
        await Task.WhenAny(call, Task.Delay(Patience * 2));
        Assert.That(call.IsCompleted, Is.True, "The call never ended.");

        try
        {
            await call;
            return null;
        }
        catch (Exception failure)
        {
            return failure;
        }
    }

    /// <summary>A caller's thread that counts how often work is sent back to it.</summary>
    private sealed class CountingContext : SynchronizationContext
    {
        private int _posts;

        /// <summary>How often work was sent back.</summary>
        public int Posts => Volatile.Read(ref _posts);

        /// <inheritdoc />
        public override void Post(SendOrPostCallback d, object? state)
        {
            Interlocked.Increment(ref _posts);
            base.Post(d, state);
        }
    }
}
