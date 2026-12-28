using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Resting;

/// <summary>
/// An opening that meets a single still waits until that still's program is gone, and then goes first: no new still
/// slips in before it. A picture that meets an opening waits for that opening's program.
/// </summary>
public sealed class WaitingOpeningTests
{
    /// <summary>How many times the race is run, since one try may never make the two meet.</summary>
    private const int Rounds = 200;

    /// <summary>How long real time is given for everyone to come to the meeting.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    /// <summary>How a single still ends while an opening waits behind it.</summary>
    public enum StillEnding
    {
        /// <summary>It gives its picture.</summary>
        Comes,

        /// <summary>Its program ends badly.</summary>
        Fails,

        /// <summary>Its caller left, and its program ended later by itself.</summary>
        CalledOff
    }

    /// <summary>
    /// The camera is opened only once the still's program is gone, however the still ends, and also when its caller
    /// left long before that.
    /// </summary>
    [Test]
    public async Task AnOpeningDuringASingleStill_WaitsUntilItsProgramIsGone([Values] StillEnding ending)
    {
        var bench = new FeedBench();
        using var callOff = new CancellationTokenSource();
        var held = bench.Stills.HoldPastItsCallOff();
        var asked = bench.AskAsync(callOff.Token);
        await CameraBench.ReachedAsync(held);
        if (ending is StillEnding.CalledOff) await callOff.CancelAsync();

        var opening = bench.Hardware.OpenAsync(CancellationToken.None);
        bool stillWaited = await CameraBench.IsStillWaitingAsync(asked);
        int openingsDuring = bench.Port.Openings;
        if (ending is StillEnding.Fails) held.Fail(CameraCause.ExitFailed);
        else held.Release();
        var heard = await CameraBench.OutcomeOfAsync(asked);
        await bench.FinishOpeningAsync(opening, opening: 1);

        Assert.Multiple(() =>
        {
            Assert.That(openingsDuring, Is.Zero, "the camera was opened beside a still");
            Assert.That(stillWaited, Is.True, "the still's caller heard back before its program was gone");
            Assert.That(bench.WatchedStills.MetTheFeed, Is.False);
            Assert.That(heard, ending switch
            {
                StillEnding.Comes => Is.Null,
                StillEnding.Fails => Is.TypeOf<CaptureFailedException>(),
                _ => Is.InstanceOf<OperationCanceledException>()
            });
            Assert.That((bench.Port.Openings, bench.Port.Programs), Is.EqualTo((1, 1)));
        });
    }

    /// <summary>
    /// A picture is asked for while the camera opens. It gets its picture from that program, no still is begun beside
    /// it, and the opening ends well.
    /// </summary>
    [Test]
    public async Task APictureDuringAnOpening_GetsItsPicture_AndNoStillIsBegun()
    {
        var bench = new FeedBench();
        var opening = bench.Hardware.OpenAsync(CancellationToken.None);
        await bench.FeedAsync(1);

        var asked = bench.AskAsync();
        await bench.FinishOpeningAsync(opening, opening: 1);
        var heard = await CameraBench.OutcomeOfAsync(asked);

        Assert.Multiple(() =>
        {
            Assert.That(heard, Is.Null);
            Assert.That(bench.Stills.StillsStarted, Is.Zero, "a still was begun beside the opening camera");
            Assert.That(bench.WatchedStills.MetTheFeed, Is.False);
            Assert.That((bench.Port.Openings, bench.Port.Programs), Is.EqualTo((1, 1)));
        });
    }

    /// <summary>
    /// A picture is asked for just as the still ends, before the opening behind it could make its move. The picture is
    /// busy, and the opening is the next to have the camera.
    /// </summary>
    [Test]
    public async Task AnOpeningThatWaits_GoesBeforeANewPicture()
    {
        var bench = new FeedBench();
        var held = bench.Stills.HoldPastItsCallOff();
        var running = bench.AskAsync();
        await CameraBench.ReachedAsync(held);
        var context = new HeldContext();
        var opening = context.Begin(() => bench.Hardware.OpenAsync(CancellationToken.None));

        held.Release();
        await FeedBench.StillOfAsync(running);
        await FeedBench.AssertBecomesAsync(() => context.HoldsACall, "the opening never heard that the still was over");
        int openingsBefore = bench.Port.Openings;
        var between = await CameraBench.OutcomeOfAsync(bench.AskAsync());
        context.LetGo();
        await bench.FinishOpeningAsync(opening, opening: 1);

        Assert.Multiple(() =>
        {
            Assert.That(openingsBefore, Is.Zero, "the opening had made its move, so nothing came between");
            Assert.That(between, Is.TypeOf<CameraBusyException>());
            Assert.That(bench.Stills.StillsStarted, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// An opening that is called off behind a still leaves at once, and nothing is opened for it later. It no longer
    /// goes first, so the next picture after that still is a single still again.
    /// </summary>
    [Test]
    public async Task AnOpeningThatLeavesBehindAStill_LeavesAtOnce_AndHoldsNobodyUp()
    {
        var bench = new FeedBench();
        using var callOff = new CancellationTokenSource();
        var held = bench.Stills.HoldPastItsCallOff();
        var running = bench.AskAsync();
        await CameraBench.ReachedAsync(held);
        var opening = bench.Hardware.OpenAsync(callOff.Token);

        await callOff.CancelAsync();
        bool waits = await CameraBench.IsStillWaitingAsync(opening);
        held.Release();
        var left = await CameraBench.OutcomeOfAsync(opening);
        await FeedBench.StillOfAsync(running);
        var next = await CameraBench.OutcomeOfAsync(bench.AskAsync());

        Assert.Multiple(() =>
        {
            Assert.That(waits, Is.False, "it had to wait for somebody else's still");
            Assert.That(left, Is.InstanceOf<OperationCanceledException>());
            Assert.That(next, Is.Null);
            Assert.That((bench.Stills.StillsStarted, bench.Port.Openings), Is.EqualTo((2, 0)));
        });
    }

    /// <summary>
    /// A picture and an opening meet at a camera at rest, the opening a little later each round. Whatever order falls
    /// out is safe: the opening gets its picture, the other call gets one or is busy, and a still never runs beside the
    /// open camera. Which comes first is the machine's luck, so each order has a test of its own above.
    /// </summary>
    [Test]
    public async Task APictureThatMeetsAnOpening_NeverRunsBesideIt()
    {
        int singleStills = 0;
        for (var round = 1; round <= Rounds; round++)
        {
            var bench = new FeedBench();
            using var together = new Barrier(2);
            var asking = Task.Factory.StartNew(() =>
            {
                Assert.That(together.SignalAndWait(Patience), Is.True, "not everyone came");
                Thread.SpinWait(Rounds);
                return bench.AskAsync();
            }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
            Assert.That(together.SignalAndWait(Patience), Is.True, "not everyone came");
            Thread.SpinWait(round * 2);
            var opening = bench.Hardware.OpenAsync(CancellationToken.None);
            var asked = await asking;
            await bench.SendPicturesUntilAsync(Task.WhenAll(asked, opening));

            var heard = await CameraBench.OutcomeOfAsync(asked);
            Assert.That(heard, Is.Null.Or.TypeOf<CameraBusyException>(), $"round {round}, the picture");
            Assert.That(await CameraBench.OutcomeOfAsync(opening), Is.Null, $"round {round}, the opening");
            Assert.That(bench.WatchedStills.MetTheFeed, Is.False, $"round {round}, a still beside the open camera");
            Assert.That((bench.Port.Openings, bench.Port.Programs), Is.EqualTo((1, 1)), $"round {round}");
            singleStills += bench.Stills.StillsStarted;
        }

        // Said for whoever reads the run, and asked nothing of: a machine may give one order in every round.
        await TestContext.Out.WriteLineAsync($"{singleStills} of {Rounds} pictures were single stills");
    }
}
