using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera.Hardware;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Resting;

/// <summary>
/// A picture asked of a camera that rests is one single still, and opens nothing. A camera that is open or was lost,
/// or whose other program won't go, takes none.
/// </summary>
public sealed class RestingStillTests
{
    /// <summary>A picture the open camera can't give, since its lens is set for it alone.</summary>
    private static readonly PictureRequest OfItsOwn = new() { Focus = new PictureFocus.AtDistance(2.5) };

    /// <summary>
    /// A camera that was never opened, or was closed again, takes one single still for each picture, one with settings
    /// of its own too, and is not opened by the asking.
    /// </summary>
    [Test]
    public async Task ACameraAtRest_TakesASingleStill_WhateverItsSettings([Values] bool wasOpen)
    {
        var bench = wasOpen ? (await FeedBench.OpenAsync()).Bench : new FeedBench();
        await bench.Hardware.CloseAsync();
        int openingsBefore = bench.Port.Openings;

        var usual = await CameraBench.OutcomeOfAsync(bench.AskAsync());
        var ofItsOwn = await CameraBench.OutcomeOfAsync(
            bench.Hardware.CaptureStillAsync(OfItsOwn, CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(usual, Is.Null);
            Assert.That(ofItsOwn, Is.Null);
            Assert.That(bench.Stills.Requests, Is.EqualTo(new[] { PictureRequest.Usual, OfItsOwn }));
            Assert.That((bench.Port.Openings, bench.Port.Programs), Is.EqualTo((openingsBefore, 0)));
        });
    }

    /// <summary>While the camera is open a picture is its next one, and no single still is taken.</summary>
    [Test]
    public async Task AnOpenCamera_GivesItsNextPicture_AndTakesNoSingleStill()
    {
        var (bench, _) = await FeedBench.OpenAsync();

        var asked = bench.AskAsync();
        bench.Clock.Advance(FeedBench.Pace);
        var heard = await CameraBench.OutcomeOfAsync(asked);

        Assert.That(heard, Is.Null);
        Assert.That(bench.Stills.StillsStarted, Is.Zero);
    }

    /// <summary>
    /// A camera that was lost is not one that rests. A picture hears the loss, which a single still would hide.
    /// </summary>
    [Test]
    public async Task ALostCamera_TakesNoSingleStill_AndSaysWhy()
    {
        var (bench, feed) = await FeedBench.OpenAsync();
        feed.Die();
        await FeedBench.AssertBecomesAsync(() => bench.Hardware.Lost is not null, "the loss was never kept");

        var heard = await FeedBench.CauseOfAsync(bench.AskAsync());

        Assert.Multiple(() =>
        {
            Assert.That(heard, Is.EqualTo(CameraCause.ExitFailed));
            Assert.That(bench.Stills.StillsStarted, Is.Zero);
        });
    }

    /// <summary>
    /// A single still's program that couldn't be ended may still hold the module, so nothing opens the camera until
    /// that program is gone.
    /// </summary>
    [Test]
    public async Task ASingleStillThatWontGo_KeepsTheCameraFromOpening()
    {
        var bench = new FeedBench();
        bench.Stills.Fail(CameraCause.Unreapable);
        await CameraBench.OutcomeOfAsync(bench.AskAsync());

        bool holds = bench.Hardware.HoldsAChild;
        using var patience = new CancellationTokenSource(TimeSpan.FromSeconds(1));
        var opening = await FeedBench.CauseOfAsync(bench.Hardware.OpenAsync(patience.Token));
        int openingsWhileHeld = bench.Port.Openings;
        bench.Stills.Mend();
        await bench.FinishOpeningAsync(bench.Hardware.OpenAsync(CancellationToken.None), openingsWhileHeld + 1);

        Assert.Multiple(() =>
        {
            Assert.That(holds, Is.True);
            Assert.That(openingsWhileHeld, Is.Zero, "the camera was opened beside a program that won't go");
            Assert.That(opening, Is.EqualTo(CameraCause.Unreapable));
        });
    }

    /// <summary>
    /// An opening's program that couldn't be ended may still hold the module, though the camera was never open and so
    /// never lost. A picture is refused for it, and no still is begun beside it.
    /// </summary>
    [Test]
    public async Task AnOpeningThatWontGo_KeepsASingleStillFromBeginning()
    {
        var bench = new FeedBench();
        using var callOff = new CancellationTokenSource();
        var opening = bench.Hardware.OpenAsync(callOff.Token);
        var feed = await bench.FeedAsync(1);
        feed.RefuseToEnd();
        await callOff.CancelAsync();
        await CameraBench.OutcomeOfAsync(opening);

        var heard = await FeedBench.CauseOfAsync(bench.AskAsync());

        Assert.Multiple(() =>
        {
            Assert.That(bench.Stills.StillsStarted, Is.Zero, "a still was begun beside a program that won't go");
            Assert.That(heard, Is.EqualTo(CameraCause.Unreapable));
            Assert.That(bench.Hardware.HoldsAChild, Is.True);
            Assert.That(bench.Hardware.Lost, Is.Null);
        });
    }

    /// <summary>
    /// The driver's stop comes while a single still runs. The still is called off, so its caller gets no picture, and
    /// the stop comes back only when its program has ended by itself.
    /// </summary>
    [Test]
    public async Task AStopDuringASingleStill_ComesBackOnceItsProgramIsGone()
    {
        var bench = await FeedBench.RestingAsync();
        var held = bench.Stills.HoldPastItsCallOff();
        var asked = bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
        await CameraBench.ReachedAsync(held);

        var stopping = bench.Driver.StopAsync(CancellationToken.None);
        bool waited = await CameraBench.IsStillWaitingAsync(stopping);
        held.Release();
        var stop = await CameraBench.OutcomeOfAsync(stopping);
        var heard = await CameraBench.OutcomeOfAsync(asked);

        Assert.Multiple(() =>
        {
            Assert.That(waited, Is.True, "the stop came back before the still's program was gone");
            Assert.That(stop, Is.Null);
            Assert.That(heard, Is.InstanceOf<OperationCanceledException>());
            Assert.That((bench.Stills.StillsStarted, bench.Port.Programs), Is.EqualTo((1, 0)));
        });
    }
}
