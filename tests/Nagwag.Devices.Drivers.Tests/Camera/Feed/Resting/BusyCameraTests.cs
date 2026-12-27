using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Notes;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Resting;

/// <summary>
/// A picture never waits for a single still or for a closing: it hears at once that the camera is busy, which says
/// nothing against the module.
/// </summary>
public sealed class BusyCameraTests
{
    /// <summary>A picture the open camera can't give, since its lens is set for it alone.</summary>
    private static readonly PictureRequest OfItsOwn = new() { Focus = new PictureFocus.AtDistance(2.5) };

    /// <summary>
    /// A second picture asked for while a single still runs is refused as busy at once, and the first gets its own.
    /// The next one after that is taken.
    /// </summary>
    [Test]
    public async Task ASecondPictureDuringASingleStill_IsBusyAtOnce_AndTheFirstGetsItsOwn()
    {
        var bench = await FeedBench.RestingAsync();
        var held = bench.Stills.HoldPastItsCallOff();
        var first = bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
        await CameraBench.ReachedAsync(held);

        var second = bench.Driver.CaptureAsync(OfItsOwn, CancellationToken.None);
        bool secondWaits = await CameraBench.IsStillWaitingAsync(second);
        int startedDuring = bench.Stills.StillsStarted;
        held.Release();
        var firstHeard = await CameraBench.OutcomeOfAsync(first);
        var secondHeard = await CameraBench.OutcomeOfAsync(second);
        var next = await CameraBench.OutcomeOfAsync(
            bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None));

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(startedDuring, Is.EqualTo(1), "two stills were begun at once");
            Assert.That(secondWaits, Is.False, "the second picture waited behind the first");
            Assert.That(secondHeard, Is.TypeOf<CameraBusyException>());
            Assert.That(firstHeard, Is.Null);
            Assert.That(next, Is.Null);
            await AssertTheModuleIsWellAsync(bench);
        });
    }

    /// <summary>
    /// A picture asked for while the camera is being closed is busy at once, and no still is begun beside the program
    /// that is ending. Once that is gone, the next picture is a single still.
    /// </summary>
    [Test]
    public async Task APictureWhileTheCameraCloses_IsBusyAtOnce()
    {
        var (bench, _) = await FeedBench.QualifiedAsync();
        bench.Port.HoldClosings();
        var closing = bench.Hardware.CloseAsync();
        await FeedBench.AssertComesAsync(bench.Port.ClosingReached, "the camera was never closed");

        var asked = bench.Driver.CaptureAsync(OfItsOwn, CancellationToken.None);
        bool waits = await CameraBench.IsStillWaitingAsync(asked);
        bench.Port.LetClosingsGo();
        var heard = await CameraBench.OutcomeOfAsync(asked);
        await CameraBench.OutcomeOfAsync(closing);
        int stillsDuring = bench.Stills.StillsStarted;
        var next = await CameraBench.OutcomeOfAsync(
            bench.Driver.CaptureAsync(OfItsOwn, CancellationToken.None));

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(stillsDuring, Is.Zero, "a still was begun for a picture that came during the closing");
            Assert.That(waits, Is.False, "the picture waited for the closing");
            Assert.That(heard, Is.TypeOf<CameraBusyException>());
            Assert.That(next, Is.Null);
            Assert.That(bench.Port.Openings, Is.EqualTo(1));
            await AssertTheModuleIsWellAsync(bench);
        });
    }

    /// <summary>
    /// A picture that still waits when the camera is closed on purpose hears that it is busy, never a cancellation,
    /// since its caller called nothing off. No still is begun in its place, and that is no loss.
    /// </summary>
    [Test]
    public async Task APictureThatWaitsWhenTheCameraIsClosed_IsBusy()
    {
        var (bench, _) = await FeedBench.QualifiedAsync();
        var asked = bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);

        await CameraBench.OutcomeOfAsync(bench.Hardware.CloseAsync());
        int programsAfter = bench.Port.Programs;
        var heard = await CameraBench.OutcomeOfAsync(asked);

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(bench.Stills.StillsStarted, Is.Zero, "a still was begun in its place");
            Assert.That(heard, Is.TypeOf<CameraBusyException>());
            Assert.That(programsAfter, Is.Zero, "the close came back before the program was gone");
            Assert.That(bench.Hardware.Lost, Is.Null);
            Assert.That(bench.Port.Openings, Is.EqualTo(1));
            await AssertTheModuleIsWellAsync(bench);
        });
    }

    /// <summary>
    /// The camera is closed under a picture just as its caller leaves. The caller hears that it was called off, since
    /// "busy" would tell them to ask again.
    /// </summary>
    [Test]
    public async Task APictureWhoseCallerLeavesAsTheCameraCloses_IsCalledOff()
    {
        var (bench, _) = await FeedBench.OpenAsync();
        using var callOff = new CancellationTokenSource();
        var asked = bench.AskAsync(callOff.Token);

        // The last to register hears of a call-off first, so the camera is closed before the call's own wait hears it.
        using var closesFirst = callOff.Token.Register(() =>
        {
            _ = bench.Hardware.CloseAsync();
            SpinWait.SpinUntil(() => asked.IsCompleted, TimeSpan.FromSeconds(5));
        });
        await callOff.CancelAsync();

        Assert.That(await CameraBench.OutcomeOfAsync(asked), Is.InstanceOf<OperationCanceledException>());
        Assert.That(bench.Port.Programs, Is.Zero, "the camera was never closed, so the two never met");
    }

    /// <summary>
    /// A look at the scene's light that meets a busy camera can't judge it. It says so and fails nothing.
    /// </summary>
    [Test]
    public async Task ALookAtTheLightThatMeetsABusyCamera_IsUnknown()
    {
        var bench = await FeedBench.RestingAsync();
        var held = bench.Stills.HoldPastItsCallOff();
        var running = bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
        await CameraBench.ReachedAsync(held);

        var looking = bench.Driver.ReadSceneLightAsync(CancellationToken.None);
        var heard = await CameraBench.OutcomeOfAsync(looking);
        SceneLight? light = heard is null ? await looking : null;
        held.Release();
        await CameraBench.OutcomeOfAsync(running);

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(heard, Is.Null);
            Assert.That(light, Is.EqualTo(SceneLight.Unknown));
            Assert.That(bench.Stills.StillsStarted, Is.EqualTo(1));
            await AssertTheModuleIsWellAsync(bench);
        });
    }

    /// <summary>Sees the module well, with no failure of it noted.</summary>
    private static async Task AssertTheModuleIsWellAsync(FeedBench bench)
    {
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
        Assert.That(bench.Journal.Findings, Does.Not.Contain(CameraFinding.StillFailed));
    }
}
