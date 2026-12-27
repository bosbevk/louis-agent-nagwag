using Nagwag.Devices.Drivers.Camera.Hardware;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Ending;

/// <summary>
/// A camera whose ending itself goes wrong, though its port promises that never happens. Nobody saw its program go, so
/// it counts as one that couldn't be ended, and nobody is left waiting for a run that is over.
/// </summary>
public sealed class BrokenEndingTests
{
    /// <summary>What goes wrong, which the port should have kept to itself.</summary>
    private static readonly InvalidOperationException Fault = new();

    /// <summary>
    /// The closing throws, or the look at whether the program went does, of a camera that died or was closed on
    /// purpose. Whoever waits hears that it couldn't be ended, the close comes back, and a later proof opens a fresh
    /// program instead of joining the dead one.
    /// </summary>
    [Test]
    public async Task AnEndingThatThrows_IsAProgramThatCouldntBeEnded([Values] bool theLookThrows,
        [Values] bool closedOnPurpose)
    {
        var (bench, feed) = await FeedBench.OpenAsync();
        Break(bench, theLookThrows);
        var asked = bench.AskAsync();

        if (!closedOnPurpose) feed.Die();
        var closing = closedOnPurpose ? bench.Hardware.CloseAsync() : Task.CompletedTask;
        var heard = await CameraBench.OutcomeOfAsync(asked) as CaptureFailedException;
        var closed = await FeedBench.CauseOfAsync(closing);
        var lost = bench.Hardware.Lost;
        bench.Port.MendEndings();
        await bench.FinishOpeningAsync(bench.Hardware.ProveAsync(CancellationToken.None), opening: 2);

        Assert.Multiple(() =>
        {
            Assert.That(heard?.Cause, Is.EqualTo(CameraCause.Unreapable));
            Assert.That(heard?.InnerException, Is.SameAs(Fault));
            Assert.That(lost?.Failure, Is.SameAs(heard));
            Assert.That(closed, Is.EqualTo(closedOnPurpose ? CameraCause.Unreapable : (CameraCause?)null));
            Assert.That(bench.Port.Openings, Is.EqualTo(2));
        });
    }

    /// <summary>
    /// What the program said of its first failure is kept, since the log would otherwise tell only that it wouldn't
    /// go.
    /// </summary>
    [Test]
    public async Task AnEndingThatThrows_KeepsWhatTheProgramSaid()
    {
        var bench = new FeedBench();
        bench.Port.FailOpenings(new CaptureFailedException(CameraCause.ExitFailed, "no cameras available"));
        Break(bench, theLookThrows: true);

        var proof = await CameraBench.OutcomeOfAsync(bench.Hardware.ProveAsync(CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That((proof as CaptureFailedException)?.Cause, Is.EqualTo(CameraCause.Unreapable));
            Assert.That((proof as CaptureFailedException)?.Detail, Is.EqualTo("no cameras available"));
        });
    }

    /// <summary>
    /// A caller called off while its broken opening is being ended still comes back, with the ending's own failure.
    /// </summary>
    [Test]
    public async Task ACalledOffOpening_WhoseEndingThrows_StillComesBack([Values] bool theLookThrows)
    {
        var bench = new FeedBench();
        Break(bench, theLookThrows);
        using var callOff = new CancellationTokenSource();
        var proof = bench.Hardware.ProveAsync(callOff.Token);
        await bench.FeedAsync(1);

        await callOff.CancelAsync();

        Assert.That(await FeedBench.CauseOfAsync(proof), Is.EqualTo(CameraCause.Unreapable));
    }

    /// <summary>Makes the camera's ending throw, by its closing or by the look after it.</summary>
    private static void Break(FeedBench bench, bool theLookThrows)
    {
        if (theLookThrows)
            bench.Port.BreakLooks(Fault);
        else
            bench.Port.BreakClosings(Fault);
    }
}
