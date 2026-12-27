using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Tests.Camera.Feed;

namespace Nagwag.Devices.Drivers.Tests.Camera.Heat.Sharing;

/// <summary>
/// However a program of the camera ends, the heat hears of that end once: one it never heard of would keep the camera
/// from ever resting, and one too many would let it rest while it works. It takes from the end what the photo said.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class ProgramsEndHeardTests
{
    /// <summary>How a single still's program can end.</summary>
    public enum StillsEnd
    {
        /// <summary>It gives its picture.</summary>
        GivesAPicture,

        /// <summary>It fails.</summary>
        Fails,

        /// <summary>Its caller gives up before its program began.</summary>
        IsCalledOff,

        /// <summary>The driver stops while it is under way.</summary>
        IsStopped
    }

    /// <summary>How the program of a camera that is opened can end.</summary>
    public enum FeedsEnd
    {
        /// <summary>It never opens.</summary>
        FailsToOpen,

        /// <summary>The only one who wanted it open gives up before its first picture.</summary>
        IsGivenUp,

        /// <summary>The driver stops before its first picture.</summary>
        IsStoppedBeforeItOpens,

        /// <summary>The driver stops while it is open.</summary>
        IsStoppedWhileOpen,

        /// <summary>It dies while it is open.</summary>
        IsLost,

        /// <summary>It was opened for a proof, which has its picture.</summary>
        ProvedTheCamera
    }

    /// <summary>What gives nothing that counts as a reading, nor as a lost one.</summary>
    public enum Silence
    {
        /// <summary>A still that failed.</summary>
        FailedStill,

        /// <summary>A still whose caller gave up before its program began.</summary>
        StillThatNeverBegan,

        /// <summary>A picture without a number, for a proof of a camera somebody else keeps open.</summary>
        ProofOfAnOpenCamera
    }

    /// <summary>However a single still ends, the camera can rest after it, and not during the next one.</summary>
    [Test]
    public async Task TheEndOfAStill_IsHeardOnce([Values] StillsEnd end)
    {
        var bench = new CameraBench();
        await TakeStillAsync(bench, end);

        AssertEachEndWasHeardOnce(bench.Heat, bench.Hardware.HoldsAChild);
    }

    /// <summary>However an opened camera ends, it can rest after that, and not while the next program runs.</summary>
    [Test]
    public async Task TheEndOfAnOpenCamera_IsHeardOnce([Values] FeedsEnd end)
    {
        var bench = new FeedBench();
        await (end switch
        {
            FeedsEnd.FailsToOpen => FailToOpenAsync(bench),
            FeedsEnd.IsGivenUp => GiveUpOpeningAsync(bench),
            FeedsEnd.IsStoppedBeforeItOpens => StopBeforeItOpensAsync(bench),
            FeedsEnd.IsStoppedWhileOpen => StopWhileOpenAsync(bench),
            FeedsEnd.IsLost => LoseAsync(bench),
            FeedsEnd.ProvedTheCamera => bench.FinishOpeningAsync(bench.Hardware.ProveAsync(CancellationToken.None), 1),
            _ => throw new ArgumentOutOfRangeException(nameof(end))
        });

        AssertEachEndWasHeardOnce(bench.Heat, bench.Hardware.HoldsAChild);
    }

    /// <summary>
    /// A single still's program that couldn't be ended may still hold the camera, so an hour of looks that find its
    /// power off starts no rest. The first look after it went does.
    /// </summary>
    [Test]
    public async Task AStillThatCantBeEnded_NeverCountsAsGone()
    {
        var bench = new CameraBench();
        bench.Hardware.Fail(CameraCause.Unreapable);
        Assert.That(await CameraBench.OutcomeOfAsync(bench.Driver.QualifyAsync(CancellationToken.None)), Is.Not.Null);

        List<TimeSpan?> rests = [];
        for (var minute = 0; minute <= 60; minute++)
        {
            rests.Add(RestAfterALook(bench.Heat, bench.Hardware.HoldsAChild));
            bench.Clock.Advance(TimeSpan.FromMinutes(1));
        }

        bench.Hardware.Mend();

        Assert.That(rests, Is.All.Null);
        Assert.That(RestAfterALook(bench.Heat, bench.Hardware.HoldsAChild), Is.EqualTo(TimeSpan.Zero));
    }

    /// <summary>The same of a camera that was open and refuses to end when it is closed.</summary>
    [Test]
    public async Task AnOpenCameraThatCantBeEnded_NeverCountsAsGone()
    {
        var (bench, feed) = await FeedBench.OpenAsync();
        feed.RefuseToEnd();
        Assert.That(await CameraBench.OutcomeOfAsync(bench.Hardware.CloseAsync()), Is.Not.Null);

        List<TimeSpan?> rests = [];
        for (var minute = 0; minute <= 60; minute++)
        {
            rests.Add(RestAfterALook(bench.Heat, bench.Hardware.HoldsAChild));
            bench.Clock.Advance(TimeSpan.FromMinutes(1));
        }

        bench.Port.LetStuckProgramGo(feed);

        Assert.That(rests, Is.All.Null);
        Assert.That(RestAfterALook(bench.Heat, bench.Hardware.HoldsAChild), Is.EqualTo(TimeSpan.Zero));
    }

    /// <summary>
    /// A still that gives no picture isn't one that came without a number, so it takes no reading away, and nor does a
    /// picture of a camera that is kept open, which sends its next one at once.
    /// </summary>
    [Test]
    public async Task WhatGivesNoReading_LosesNone([Values] Silence silence)
    {
        var (open, single) = (new FeedBench(), new CameraBench());
        var heat = silence is Silence.ProofOfAnOpenCamera ? open.Heat : single.Heat;
        GoRoundBesideACoolPi(heat, silence is Silence.ProofOfAnOpenCamera ? open.Clock : single.Clock);
        Assert.That(heat.JudgeNow(), Is.EqualTo(HeatStage.Normal));

        await (silence switch
        {
            Silence.FailedStill => TakeStillAsync(single, StillsEnd.Fails),
            Silence.StillThatNeverBegan => TakeStillAsync(single, StillsEnd.IsCalledOff),
            Silence.ProofOfAnOpenCamera => ProveWhileOpenAsync(open),
            _ => throw new ArgumentOutOfRangeException(nameof(silence))
        });

        Assert.That(heat.JudgeNow(), Is.EqualTo(HeatStage.Normal));
    }

    /// <summary>
    /// A photo that came alone and says nothing of its warmth is a lost reading at once, as a single still and as the
    /// one picture a proof opened the camera for.
    /// </summary>
    [Test]
    public async Task APhotoThatCameAlone_WithoutANumber_IsALostReading([Values] bool isOpenedForIt)
    {
        var (fed, single) = (new FeedBench(), new CameraBench());
        var heat = isOpenedForIt ? fed.Heat : single.Heat;
        GoRoundBesideACoolPi(heat, isOpenedForIt ? fed.Clock : single.Clock);
        single.Hardware.SetSensorCelsius(null);

        await (isOpenedForIt ? ProveWithoutANumberAsync(fed) : TakeStillAsync(single, StillsEnd.GivesAPicture));

        Assert.That(heat.JudgeNow(), Is.Null);
    }

    /// <summary>Takes the still that proves this driver, which ends in this way.</summary>
    private static async Task TakeStillAsync(CameraBench bench, StillsEnd end)
    {
        using var callOff = new CancellationTokenSource();
        var held = bench.Hardware.Hold();
        var taken = bench.Driver.QualifyAsync(callOff.Token);
        await CameraBench.ReachedAsync(held);

        switch (end)
        {
            case StillsEnd.GivesAPicture:
                held.Release();
                break;
            case StillsEnd.Fails:
                held.Fail(CameraCause.ExitFailed);
                break;
            case StillsEnd.IsCalledOff:
                await callOff.CancelAsync();
                break;
            case StillsEnd.IsStopped:
                await CameraBench.OutcomeOfAsync(bench.Driver.StopAsync(CancellationToken.None));
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(end));
        }

        var outcome = await CameraBench.OutcomeOfAsync(taken);
        Assert.That(outcome is null, Is.EqualTo(end is StillsEnd.GivesAPicture));
    }

    /// <summary>Asks for the camera to be opened, and it can't be.</summary>
    private static async Task FailToOpenAsync(FeedBench bench)
    {
        bench.Port.FailOpenings(new CaptureFailedException(CameraCause.StartFailed));
        Assert.That(await FeedBench.CauseOfAsync(bench.Hardware.OpenAsync(CancellationToken.None)),
            Is.EqualTo(CameraCause.StartFailed));
    }

    /// <summary>Asks for the camera to be opened, and leaves before it is.</summary>
    private static async Task GiveUpOpeningAsync(FeedBench bench)
    {
        using var callOff = new CancellationTokenSource();
        bench.Port.HoldOpenings();
        var opening = bench.Hardware.OpenAsync(callOff.Token);
        await FeedBench.AssertComesAsync(bench.Port.OpeningReached, "the opening never began");

        await callOff.CancelAsync();
        Assert.That(await CameraBench.OutcomeOfAsync(opening), Is.InstanceOf<OperationCanceledException>());
    }

    /// <summary>Stops the driver while the camera is being opened for its proof.</summary>
    private static async Task StopBeforeItOpensAsync(FeedBench bench)
    {
        bench.Port.HoldOpenings();
        var qualifying = bench.Driver.QualifyAsync(CancellationToken.None);
        await FeedBench.AssertComesAsync(bench.Port.OpeningReached, "the opening never began");

        Assert.That(await CameraBench.OutcomeOfAsync(bench.Driver.StopAsync(CancellationToken.None)), Is.Null);
        Assert.That(await CameraBench.OutcomeOfAsync(qualifying), Is.Not.Null);
    }

    /// <summary>Opens the camera to stay open, and stops the driver over it.</summary>
    private static async Task StopWhileOpenAsync(FeedBench bench)
    {
        await bench.FinishOpeningAsync(bench.Hardware.OpenAsync(CancellationToken.None), 1);
        Assert.That(await CameraBench.OutcomeOfAsync(bench.Driver.StopAsync(CancellationToken.None)), Is.Null);
    }

    /// <summary>Opens the camera to stay open, and its program dies.</summary>
    private static async Task LoseAsync(FeedBench bench)
    {
        var feed = await bench.FinishOpeningAsync(bench.Hardware.OpenAsync(CancellationToken.None), 1);
        feed.Die();
        await bench.AssertLostAsync();
    }

    /// <summary>Proves the camera by opening it, with a picture that says nothing of its warmth.</summary>
    private static async Task ProveWithoutANumberAsync(FeedBench bench)
    {
        var proof = bench.Hardware.ProveAsync(CancellationToken.None);
        (await bench.FeedAsync(1)).SetSensorCelsius(null);
        await bench.FinishOpeningAsync(proof, 1);
    }

    /// <summary>Opens the camera to stay open, and proves it by its next picture, which has no number.</summary>
    private static async Task ProveWhileOpenAsync(FeedBench bench)
    {
        var feed = await bench.FinishOpeningAsync(bench.Hardware.OpenAsync(CancellationToken.None), 1);
        feed.SetSensorCelsius(null);
        var proof = bench.Hardware.ProveAsync(CancellationToken.None);
        bench.Clock.Advance(FeedBench.Pace);
        await FeedBench.StillOfAsync(proof);
    }

    /// <summary>
    /// Checks that nothing counts as running, by a look that starts the rest, and that one more program does, by a look
    /// that ends it.
    /// </summary>
    private static void AssertEachEndWasHeardOnce(CameraHeat heat, bool holdsAChild)
    {
        Assert.That(RestAfterALook(heat, holdsAChild), Is.EqualTo(TimeSpan.Zero), "an end was never heard");

        heat.BeginProgram();
        Assert.That(RestAfterALook(heat, holdsAChild), Is.Null, "an end was heard more than once");
    }

    /// <summary>How long the camera has rested after one more look, which finds its power off.</summary>
    private static TimeSpan? RestAfterALook(CameraHeat heat, bool holdsAChild)
    {
        heat.TakeLook(heat.BeginLook(), CameraPowerStatus.Off, holdsAChild);
        return heat.RestNow();
    }

    /// <summary>Tells the heat of one round of its watch now, which finds the Pi's chip cool.</summary>
    private static void GoRoundBesideACoolPi(CameraHeat heat, TimeProvider clock)
    {
        heat.JudgePi(new PiTemperature(40, clock.GetTimestamp()));
        heat.HearOfARoundsEnd();
    }
}
