using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Notes;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Failing;

/// <summary>
/// An opening has a longer limit of its own, from its start to the picture that opens the camera. One that is later
/// than that is ended, and it is no loss, since the camera was never open.
/// </summary>
public sealed class LateOpeningTests
{
    /// <summary>The smallest step of the clock.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    /// <summary>How long an opening may take.</summary>
    private static readonly TimeSpan LongestOpening = FeedLimits.Provisional.LongestOpening;

    /// <summary>What can keep an opening from its first picture.</summary>
    public enum Delay
    {
        /// <summary>The program never gets as far as a feed.</summary>
        NeverStarts,

        /// <summary>It runs, but sends nothing.</summary>
        NeverSends,

        /// <summary>It sends pictures, but only from before the opening began.</summary>
        SendsOldOnes
    }

    /// <summary>
    /// A first picture that comes a tick before the limit still opens the camera. From then on it is an open camera
    /// like any other, which is lost when it is quiet for that much shorter time.
    /// </summary>
    [Test]
    public async Task AFirstPictureJustInTime_OpensTheCamera_WhichMayThenBeQuietOnlyBriefly()
    {
        var bench = new FeedBench();
        var opening = bench.Hardware.OpenAsync(CancellationToken.None);
        var feed = await bench.FeedAsync(1);
        feed.GoQuiet();

        bench.Clock.Advance(LongestOpening - Tick);
        feed.SendTakenAt(bench.Clock.GetTimestamp());
        await FeedBench.StillOfAsync(opening);
        await FeedBench.AssertBecomesAsync(() => bench.Port.HasDealtWith(1), "the reader stopped reading");
        int programs = bench.Port.Programs;
        bench.Clock.Advance(FeedLimits.Provisional.LongestQuiet);
        await bench.AssertLostAsync();

        Assert.That(programs, Is.EqualTo(1));
        Assert.That(bench.Hardware.Lost?.Failure.Cause, Is.EqualTo(CameraCause.TimedOut));
    }

    /// <summary>
    /// The start's check gets no picture that counts. A tick before the limit it still waits. At it the program is
    /// ended, the check fails as no response, and no loss is kept.
    /// </summary>
    [Test]
    public async Task AnOpeningWithoutItsFirstPicture_IsEndedAtItsLimit_AndIsNoLoss([Values] Delay delay)
    {
        var bench = new FeedBench();
        if (delay is Delay.NeverStarts) bench.Port.HoldOpenings();
        long began = bench.Clock.GetTimestamp();
        var check = bench.Driver.QualifyAsync(CancellationToken.None);
        await FeedBench.AssertComesAsync(bench.Port.OpeningReached, "nothing was opened");
        if (delay is not Delay.NeverStarts) (await bench.FeedAsync(1)).GoQuiet();

        bench.Clock.Advance(LongestOpening / 2);
        if (delay is Delay.SendsOldOnes)
        {
            (await bench.FeedAsync(1)).SendTakenAt(began - 1);
            await FeedBench.AssertBecomesAsync(() => bench.Port.HasDealtWith(1), "the reader stopped reading");
        }

        bench.Clock.Advance(LongestOpening / 2 - Tick);
        bool waited = await CameraBench.IsStillWaitingAsync(check);
        bench.Clock.Advance(Tick);
        var outcome = await CameraBench.OutcomeOfAsync(check);

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(waited, Is.True, "the opening was given up too soon");
            Assert.That(outcome, CameraBench.FailedAsTheModule(PartReason.NoResponse));
            Assert.That(bench.Journal.Notes.Single(note => note.Finding is CameraFinding.StillFailed).Failure?.Cause,
                Is.EqualTo(CameraCause.TimedOut));
            Assert.That((bench.Port.Openings, bench.Port.Programs), Is.EqualTo((1, 0)));
            Assert.That(bench.Hardware.Lost, Is.Null);
            Assert.That((await bench.ModuleAsync()).Reason, Is.EqualTo(PartReason.NoResponse));
        });
    }
}
