using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Tests.Camera.Cooling;
using Nagwag.Devices.Drivers.Tests.Camera.Feed.Bench;
using Nagwag.Devices.Drivers.Tests.Camera.Feed.Warmth;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Checking;

/// <summary>
/// The Pi's chip gets too hot while somebody waits on the camera and no picture comes. They hear so within a second,
/// and nothing is started for them, neither a second opening nor a single still.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class WaitersAsItStopsTests
{
    /// <summary>How the camera is as somebody asks something of it.</summary>
    public enum Camera
    {
        /// <summary>It is being opened, and hasn't sent a picture.</summary>
        Opening,

        /// <summary>It is open, between two pictures.</summary>
        Open
    }

    /// <summary>
    /// They hear it while the camera's program is still there, and only once: the camera counts as closed from the
    /// moment that was decided, however long its program takes and however often it is asked to close.
    /// </summary>
    [Test]
    public async Task WhoeverWaits_HearsThatItIsTooHot_AndNothingStarts([Values] Camera camera,
        [Values(Question.Picture, Question.Opening)] Question question)
    {
        var bench = await FeedBench.RestingAsync();
        var opening = bench.Hardware.OpenAsync(CancellationToken.None);
        var feed = await bench.FeedAsync(2);
        if (camera is Camera.Open) await bench.FinishOpeningAsync(opening, opening: 2);
        feed.GoQuiet();
        bench.Port.HoldClosings();
        var asked = bench.AskAsync(question);

        bench.Pi.Say(75);
        bench.Clock.Advance(CheckedCamera.Second);
        var heard = await CameraBench.OutcomeOfAsync(asked);
        int programs = bench.Port.Programs;
        long? decidedAt = bench.Heat.ClosedForHeatAt;
        bench.Clock.Advance(CheckedCamera.Second * 3);
        bench.Port.LetClosingsGo();
        await OpenCameraWatch.AssertGoneAsync(bench);

        Assert.That(heard, CameraBench.FailedAsTheModule(PartReason.Overheated));
        Assert.That(programs, Is.EqualTo(1), "the program that was still there");
        Assert.That(await CameraBench.OutcomeOfAsync(opening), camera is Camera.Open
            ? Is.Null
            : CameraBench.FailedAsTheModule(PartReason.Overheated), "whoever opened it");
        Assert.That(bench.Heat.ClosedForHeatAt, Is.EqualTo(decidedAt), "when it closed");
        Assert.That((bench.Port.Openings, bench.Stills.StillsStarted), Is.EqualTo((2, 0)));
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(StoppedCamera.Overheated));
        OpenCameraWatch.AssertNothingWentWrong(bench);
    }

    /// <summary>
    /// Somebody closed the camera on purpose, and somebody else waits for its program to go so they can open it again.
    /// Meanwhile the Pi gets too hot. They hear so, and the camera stays closed.
    /// </summary>
    [Test]
    public async Task WhoeverWaitsForItToClose_DoesNotOpenItAgain()
    {
        var (bench, _) = await FeedBench.QualifiedAsync();
        bench.Port.HoldClosings();
        var closing = bench.Hardware.CloseAsync();
        await FeedBench.AssertComesAsync(bench.Port.ClosingReached, "it was never closed");
        var opening = bench.Hardware.OpenAsync(CancellationToken.None);
        bool waited = await CameraBench.IsStillWaitingAsync(opening);

        bench.Pi.Say(75);
        bench.Port.LetClosingsGo();
        var heard = await CameraBench.OutcomeOfAsync(opening);

        Assert.That(await CameraBench.OutcomeOfAsync(closing), Is.Null);
        Assert.That(waited, Is.True, "it didn't wait for the program");
        Assert.That(heard, CameraBench.FailedAsTheModule(PartReason.Overheated));
        Assert.That((bench.Port.Openings, bench.Stills.StillsStarted), Is.EqualTo((1, 0)));
    }
}
