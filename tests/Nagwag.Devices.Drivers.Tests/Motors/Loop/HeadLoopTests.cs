using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Devices.Drivers.Tests.Motors.Loop;

/// <summary>
/// The head's tests move their clock on only between two of the loop's passes, so a slow machine can't make a pass read
/// a later time than the test meant.
/// </summary>
public sealed class HeadLoopTests
{
    /// <summary>
    /// The rig waits for all a pass does and not only for its reads, here in a pass whose first pulse hangs. Once that
    /// one is let go both motors have been told everything, with nothing left to wait for.
    /// </summary>
    [Test]
    public async Task APassOfTheRig_EndsOnlyOnceTheLoopsPassHas()
    {
        await using var rig = new HeadRig(AimAngles.Home);
        await rig.StartAsync();
        var hung = rig.Pan.HangWrite();
        var turn = rig.AimAsync(30, 10);

        var pass = rig.PassAsync(1);
        await Task.WhenAny(hung.Reached, Task.Delay(HeadRig.Patience));
        await Task.Delay(200);
        bool endedEarly = pass.IsCompleted;
        hung.LetGo();
        await pass;

        Assert.That((rig.Pan.Writes.Count, rig.Tilt.Writes.Count), Is.EqualTo((2, 2)), "as the pass ended");
        Assert.That(endedEarly, Is.False, "The rig's pass ended while the loop's still hung.");
        Assert.That(await rig.FinishTurnAsync(turn), Is.Null);
    }

    /// <summary>
    /// The rig lets no pass go by once a turn has ended, however late its caller hears of it. So the time by then is
    /// the one in the turn's own note, twenty times in a row.
    /// </summary>
    [Test]
    public async Task TheRigsTurn_EndsInThePassThatEndsIt()
    {
        await using var rig = new HeadRig(AimAngles.Home);
        await rig.StartAsync();

        for (int turn = 1; turn <= 20; turn++)
        {
            int way = turn % 2 == 0 ? -1 : 1;
            Assert.That(await rig.TurnAsync(30 * way, 10 * way), Is.Null, $"turn {turn}");

            var note = rig.Journal.WaitForTurns(turn)[turn - 1];
            Assert.That(note.EndedUtc, Is.EqualTo(rig.Clock.GetUtcNow()), $"turn {turn}");
        }
    }

    /// <summary>
    /// The rig goes by the turn it was given. Once that one has ended no pass goes by until its caller has heard,
    /// though the turn that waited behind it is in hand already.
    /// </summary>
    [Test]
    public async Task ATurnWhoseCallerHearsLate_LetsNoPassGoBy_ThoughTheNextIsInHand()
    {
        await using var rig = new HeadRig(AimAngles.Home);
        await rig.StartAsync();
        var mayHear = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var aim = rig.AimAsync(30, 10);
        var first = HearLateAsync();
        await rig.PassAsync(1);
        var second = rig.AimAsync(-30, -10);

        // From here the first turn has ended and the second is in hand, and only the first's caller hasn't heard.
        var finishing = rig.FinishTurnAsync(first);
        await aim.WaitAsync(HeadRig.Patience);
        await rig.WaitForATurnAsync();
        await HeadRig.StaysOpenAsync(finishing, "before its caller has heard");
        var stoodAtUtc = rig.Clock.GetUtcNow();

        mayHear.SetResult();
        Assert.That(await finishing, Is.Null, "the first");
        Assert.That(stoodAtUtc, Is.EqualTo(rig.Journal.WaitForTurns(1)[0].EndedUtc), "no pass went by");
        Assert.That(await rig.FinishTurnAsync(second), Is.Null, "the second");
        return;

        async Task HearLateAsync()
        {
            await aim;
            await mayHear.Task;
        }
    }

    /// <summary>
    /// With the loop held, the rig's first real wait for a start and for a turn goes on without its caller's thread. A
    /// test that blocks that thread isn't stuck on such a wait of the rig's own, though a call of the driver's may be.
    /// </summary>
    [Test]
    public async Task TheRigsWaits_NeverGoBackToTheirCallersThread()
    {
        await using var rig = new HeadRig(AimAngles.Home);
        var caller = new CountingCaller();

        // The loop is held each time, so the rig has to wait while it is still on its caller's thread. The driver is
        // asked outside it, since only the rig's own waits are meant.
        var stop = rig.Pan.HangWrite();
        var start = rig.Driver.QualifyAsync(CancellationToken.None);
        var starting = caller.Call(() => rig.FinishAsync(start));
        await stop.Reached.WaitAsync(HeadRig.Patience);
        stop.LetGo();
        Assert.That(await starting, Is.Null, "the start");

        var pulse = rig.Pan.HangWrite();
        var aim = rig.AimAsync(30, 10);
        var hearing = caller.Call(() => HeadRig.ReasonOfAsync(aim));
        var turning = caller.Call(() => rig.FinishTurnAsync(aim));
        await pulse.Reached.WaitAsync(HeadRig.Patience);
        pulse.LetGo();

        Assert.That(await turning, Is.Null, "the turn");
        Assert.That(await hearing, Is.Null, "the same turn, only waited for");

        // After its first real wait the rig is on another thread, and nothing more is counted. So the rig's other
        // awaits are checked by a search, by hand, for one without ConfigureAwait.
        Assert.That(caller.Posts, Is.Zero);
    }

    /// <summary>A caller's thread that counts how often work is sent back to it.</summary>
    private sealed class CountingCaller : SynchronizationContext
    {
        private int _posts;

        /// <summary>How often work was sent back.</summary>
        public int Posts => Volatile.Read(ref _posts);

        /// <summary>Makes this call on that thread.</summary>
        public Task<T> Call<T>(Func<Task<T>> call)
        {
            var before = Current;
            SetSynchronizationContext(this);
            try
            {
                return call();
            }
            finally
            {
                SetSynchronizationContext(before);
            }
        }

        /// <inheritdoc />
        public override void Post(SendOrPostCallback d, object? state)
        {
            Interlocked.Increment(ref _posts);
            base.Post(d, state);
        }
    }
}
