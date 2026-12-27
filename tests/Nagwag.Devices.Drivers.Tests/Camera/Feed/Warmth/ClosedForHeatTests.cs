using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Tests.Camera.Feed.Bench;
using Nagwag.Devices.Drivers.Tests.Camera.Pace;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Warmth;

/// <summary>
/// An open camera that gets too warm, or whose warmth nobody can tell, is closed. Nothing starts beside its program
/// while that is there, and nobody who waited on it waits for ever.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class ClosedForHeatTests
{
    /// <summary>What closes an open camera.</summary>
    public enum Cause
    {
        /// <summary>Its chip says 48.</summary>
        TooWarm,

        /// <summary>Its chip says 50.</summary>
        TooHot,

        /// <summary>The Pi's chip can't be read any more.</summary>
        PiLost,

        /// <summary>Its pictures come without a number.</summary>
        CameraLost
    }

    /// <summary>Longer than any reading may be lost before the camera closes.</summary>
    private static readonly TimeSpan LongEnough = TimeSpan.FromSeconds(60);

    /// <summary>
    /// The camera turns warm, and its program takes a minute to end. A photo asked meanwhile takes no still beside it:
    /// it is told to wait its ten seconds, and once those are over that the camera is busy. One that is asked anew once
    /// the program is gone takes one.
    /// </summary>
    [Test]
    public async Task NoStillStarts_WhileTheOpenProgramIsThere()
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();
        bench.Port.HoldClosings();
        feed.SetSensorCelsius(48);
        bench.Clock.Advance(FeedBench.Pace);
        await FeedBench.AssertComesAsync(bench.Port.ClosingReached, "the warm camera was never closed");

        var asItCloses = await OutcomeOfAPhotoAsync(bench);
        bench.Clock.Advance(TimeSpan.FromMinutes(1));
        var aMinuteOn = await OutcomeOfAPhotoAsync(bench);
        int stillsBeside = bench.Stills.StillsStarted;

        bench.Port.LetClosingsGo();
        await OpenCameraWatch.AssertGoneAsync(bench);
        var onceItIsGone = await OutcomeOfAPhotoAsync(bench);

        Assert.Multiple(() =>
        {
            Assert.That(stillsBeside, Is.Zero, "stills beside the program");
            Assert.That(asItCloses, SlowedPhotos.TooSoon(10), "as it closes");
            Assert.That(aMinuteOn, Is.TypeOf<CameraBusyException>(), "a minute on");
            Assert.That((onceItIsGone, bench.Stills.StillsStarted), Is.EqualTo(((Exception?)null, 1)));
        });
        OpenCameraWatch.AssertNothingWentWrong(bench);
    }

    /// <summary>
    /// Each reason closes the camera by itself, with nobody asking for anything, and is what its health says then. A
    /// photo ten seconds later is one single still where the camera may still take one, and none where it is too hot.
    /// </summary>
    [TestCase(Cause.TooWarm, PartCondition.Degraded, PartReason.Overheated, 1)]
    [TestCase(Cause.TooHot, PartCondition.Unavailable, PartReason.Overheated, 0)]
    [TestCase(Cause.PiLost, PartCondition.Degraded, PartReason.HeatUnread, 1)]
    [TestCase(Cause.CameraLost, PartCondition.Degraded, PartReason.HeatUnread, 1)]
    public async Task EachReason_ClosesTheOpenCamera_AndIsSaid(Cause cause, PartCondition condition, PartReason reason,
        int stills)
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();
        await AssertStaysOpenAsync(bench);

        if (cause is Cause.PiLost)
            bench.Pi.StopAnswering();
        else
            feed.SetSensorCelsius(WhatItSays(cause));
        var closing = await OpenCameraWatch.TimeToItsClosingAsync(bench, LongEnough);
        Assert.That(closing, Is.Not.Null, "it is open still");
        await OpenCameraWatch.AssertGoneAsync(bench);

        var module = await bench.ModuleAsync();
        bench.Clock.Advance(SlowedPhotos.Rest);
        var photo = await OutcomeOfAPhotoAsync(bench);

        Assert.Multiple(() =>
        {
            Assert.That(module, Is.EqualTo(new PartHealth(DevicePart.CameraModule, condition, reason)));
            Assert.That(bench.Stills.StillsStarted, Is.EqualTo(stills));
            Assert.That(photo, stills > 0 ? Is.Null : CameraBench.FailedAsTheModule(reason));
        });
        OpenCameraWatch.AssertNothingWentWrong(bench);
    }

    /// <summary>
    /// Somebody waits for the open camera's next picture, or to open it too, as the Pi beside it turns too warm or too
    /// hot. They hear so though the program ignores its close, and nothing is started for them.
    /// </summary>
    [Test]
    public async Task WhoeverWaits_HearsWhyItCloses_AndGetsNoStill(
        [Values(Question.Picture, Question.Opening)] Question question, [Values] bool isTooHot)
    {
        var (bench, _) = await FeedBench.QualifiedAsync();
        bench.Port.HoldClosings();
        var asked = bench.AskAsync(question);

        bench.Pi.Say(isTooHot ? 75 : 70);
        bench.Clock.Advance(FeedBench.Pace);
        var heard = await CameraBench.OutcomeOfAsync(asked);
        int programs = bench.Port.Programs;
        bench.Port.LetClosingsGo();
        await OpenCameraWatch.AssertGoneAsync(bench);

        Assert.Multiple(() =>
        {
            Assert.That(heard, isTooHot
                ? CameraBench.FailedAsTheModule(PartReason.Overheated)
                : OpenCameraWatch.KeptClosed());
            Assert.That(programs, Is.EqualTo(1), "the program that was still there");
            Assert.That((bench.Stills.StillsStarted, bench.Port.Openings), Is.EqualTo((0, 1)));
        });
        OpenCameraWatch.AssertNothingWentWrong(bench);
    }

    /// <summary>
    /// A trial waits for the open camera's next picture as the Pi beside it turns too warm. It takes one single still,
    /// once the program is gone and not before, and comes through. Too hot, it takes none.
    /// </summary>
    [Test]
    public async Task ATrialThatWaits_TakesOneSingleStill_OnceTheProgramIsGone([Values] bool isTooHot)
    {
        var (bench, _) = await FeedBench.QualifiedAsync();
        bench.Driver.KeepTimeout([DevicePart.CameraModule]);
        await bench.RunOnAsync(CameraModuleState.FailureHoldOff);
        bench.Port.HoldClosings();
        var trial = bench.Driver.TakeTrialAsync(CancellationToken.None);

        bench.Pi.Say(isTooHot ? 75 : 70);
        bench.Clock.Advance(FeedBench.Pace);
        await FeedBench.AssertComesAsync(bench.Port.ClosingReached, "the warm camera was never closed");
        bool waits = await CameraBench.IsStillWaitingAsync(trial);
        int stillsBeside = bench.Stills.StillsStarted;
        bench.Port.LetClosingsGo();
        var heard = await CameraBench.OutcomeOfAsync(trial);

        Assert.Multiple(() =>
        {
            Assert.That((waits, stillsBeside), Is.EqualTo((true, 0)), "while the program was there");
            Assert.That(heard, isTooHot ? CameraBench.FailedAsTheModule(PartReason.Overheated) : Is.Null);
            Assert.That((bench.Stills.StillsStarted, bench.Port.Openings), Is.EqualTo((isTooHot ? 0 : 1, 1)));
        });
        OpenCameraWatch.AssertNothingWentWrong(bench);
    }

    /// <summary>
    /// Somebody is there again while the camera's program is still ending. Cool, the camera opens once that is gone and
    /// not beside it. Too warm, it isn't opened, and they hear so without waiting for the program.
    /// </summary>
    [Test]
    public async Task OpenedAgainAsItCloses_ItNeverRunsTwice([Values] bool isTooWarm)
    {
        var (bench, _) = await FeedBench.QualifiedAsync();
        bench.Port.HoldClosings();
        var closing = bench.Hardware.CloseAsync();
        await FeedBench.AssertComesAsync(bench.Port.ClosingReached, "it was never closed");
        if (isTooWarm) bench.Pi.Say(70);

        var opening = bench.Hardware.OpenAsync(CancellationToken.None);
        bool waits = await CameraBench.IsStillWaitingAsync(opening);
        int openingsBeside = bench.Port.Openings;
        bench.Port.LetClosingsGo();
        await CameraBench.OutcomeOfAsync(closing);
        if (!isTooWarm) await bench.FinishOpeningAsync(opening, opening: 2);
        var heard = await CameraBench.OutcomeOfAsync(opening);

        Assert.Multiple(() =>
        {
            Assert.That((waits, openingsBeside), Is.EqualTo((!isTooWarm, 1)), "while the program was there");
            Assert.That(heard, isTooWarm ? OpenCameraWatch.KeptClosed() : Is.Null);
            Assert.That(bench.Port.Openings, Is.EqualTo(isTooWarm ? 1 : 2));
        });
        OpenCameraWatch.AssertNothingWentWrong(bench);
    }

    /// <summary>A cool camera is opened once and closed once in an hour's visit, however often it is judged.</summary>
    [Test]
    public async Task ACoolCamera_StaysOpenForAWholeVisit()
    {
        var (bench, _) = await FeedBench.QualifiedAsync();

        var closing = await OpenCameraWatch.TimeToItsClosingAsync(bench, TimeSpan.FromHours(1));
        await OpenCameraWatch.AssertGoneAsync(bench);

        Assert.That((closing, bench.Port.Openings), Is.EqualTo(((TimeSpan?)null, 1)));
        OpenCameraWatch.AssertNothingWentWrong(bench);
    }

    /// <summary>What the camera's chip says for this cause.</summary>
    private static double? WhatItSays(Cause cause) => cause switch
    {
        Cause.TooWarm => 48,
        Cause.TooHot => 50,
        Cause.CameraLost => null,
        _ => throw new ArgumentOutOfRangeException(nameof(cause))
    };

    /// <summary>Lets ten seconds pass over the camera as it is, and sees it open still.</summary>
    private static async Task AssertStaysOpenAsync(FeedBench bench) =>
        Assert.That(await OpenCameraWatch.TimeToItsClosingAsync(bench, TimeSpan.FromSeconds(10)), Is.Null,
            "it closed before its cause");

    /// <summary>What a photo asked of the driver heard, or none when it came.</summary>
    private static Task<Exception?> OutcomeOfAPhotoAsync(FeedBench bench) =>
        CameraBench.OutcomeOfAsync(bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None));
}
