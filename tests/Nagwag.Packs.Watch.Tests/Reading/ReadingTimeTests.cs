using Microsoft.Extensions.Time.Testing;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;

namespace Nagwag.Packs.Watch.Tests.Reading;

/// <summary>
/// How long a model may take, and who may stop it sooner: 10 seconds for one picture, 30 for several, and the caller at
/// any time.
/// </summary>
public sealed class ReadingTimeTests
{
    /// <summary>
    /// The model is told to stop when its time is up and not a tick before, and the read then ends, even though this
    /// model takes no notice.
    /// </summary>
    [TestCase(1, 10)]
    [TestCase(2, 30)]
    [TestCase(6, 30)]
    public async Task AModelThatNeverAnswers_IsStoppedWhenItsTimeIsUp(int pictures, int seconds)
    {
        var clock = new FakeTimeProvider();
        var model = PretendModel.Silent();
        var reading = Start(model, clock, pictures, CancellationToken.None);

        clock.Advance(TimeSpan.FromSeconds(seconds) - TimeSpan.FromTicks(1));
        var before = WasStopped(model);
        clock.Advance(TimeSpan.FromTicks(1));
        var after = WasStopped(model);

        // Asserted first, since a read that isn't stopped would only be waited for.
        Assert.That((before, after), Is.EqualTo(((bool?)false, (bool?)true)));
        Assert.That((await ReadingTry.CatchFailureAsync(reading)).Failure?.Why, Is.EqualTo(ReadingFailure.TimedOut));
    }

    /// <summary>A client that gives up by its own clock took too long as well.</summary>
    [Test]
    public async Task AClientThatGivesUpByItself_TookTooLong()
    {
        var model = PretendModel.Failing(new TaskCanceledException("the client's own time was up"));

        Assert.That((await ReadingTry.ReadPicturesAsync(model)).Failure?.Why, Is.EqualTo(ReadingFailure.TimedOut));
    }

    /// <summary>A caller who stops the read gets their own cancellation, at once, and never a failure.</summary>
    [Test]
    public async Task ACallerWhoStops_GetsTheirOwnCancellation()
    {
        using var caller = new CancellationTokenSource();
        var model = PretendModel.Silent();
        var reading = Start(model, new FakeTimeProvider(), 1, caller.Token);

        await caller.CancelAsync();

        Assert.That((WasStopped(model), await StopOfAsync(reading)),
            Is.EqualTo(((bool?)true, (CancellationToken?)caller.Token)));
    }

    /// <summary>A caller who had already stopped sends nothing.</summary>
    [Test]
    public async Task AStopBeforeTheStart_SendsNothing()
    {
        using var caller = new CancellationTokenSource();
        await caller.CancelAsync();
        var model = PretendModel.Silent();

        var stop = await StopOfAsync(Start(model, new FakeTimeProvider(), 1, caller.Token));

        Assert.That((stop, model.Asks.Count), Is.EqualTo(((CancellationToken?)caller.Token, 0)));
    }

    /// <summary>Starts a read of this many pictures, its time kept by this clock.</summary>
    private static Task<PictureReading> Start(PretendModel model, TimeProvider clock, int pictures,
        CancellationToken stop) =>
        new PictureReader(model, ReadingLimits.Default, clock).ReadAsync(ReadingTry.Jpegs(pictures), stop);

    /// <summary>Whether the model has been told to stop, or nothing when it was never asked.</summary>
    private static bool? WasStopped(PretendModel model) => model.Asks.SingleOrDefault()?.Stop.IsCancellationRequested;

    /// <summary>The token this read says it was stopped by, or none when it wasn't.</summary>
    private static async Task<CancellationToken?> StopOfAsync(Task<PictureReading> read)
    {
        try
        {
            await ReadingTry.CatchFailureAsync(read);
            return null;
        }
        catch (OperationCanceledException stopped)
        {
            return stopped.CancellationToken;
        }
    }
}
