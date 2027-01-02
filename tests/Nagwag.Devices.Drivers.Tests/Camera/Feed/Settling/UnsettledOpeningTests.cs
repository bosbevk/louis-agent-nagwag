using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Heat;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Settling;

/// <summary>
/// A camera that has just been opened gives whoever holds it open its first picture that isn't black, and a single
/// photo only once the light has settled. It counts as open from its first, and a proof is content with that one.
/// </summary>
public sealed class UnsettledOpeningTests
{
    /// <summary>
    /// A nearly black picture proves the camera and opens nothing for anybody. The next one goes to whoever opens it,
    /// marked, and a single photo that was asked for meanwhile waits until the light has settled.
    /// </summary>
    [Test]
    public async Task AnOpening_TakesTheFirstThatIsNotBlack_AndASinglePhotoWaitsForTheLight()
    {
        var bench = new FeedBench();
        var opening = bench.Hardware.OpenAsync(CancellationToken.None);
        var feed = await bench.FeedAsync(1);
        feed.SetLight(hasSettled: false, brightness: 0.001);
        var proof = bench.Hardware.ProveAsync(CancellationToken.None);

        await bench.RunOnAsync(FeedBench.Pace);
        var proved = await FeedBench.StillOfAsync(proof);
        var asked = bench.AskAsync();
        bool isPassedOver = await CameraBench.IsStillWaitingAsync(opening);
        feed.SetLight(hasSettled: false, brightness: 0.1);
        await bench.RunOnAsync(FeedBench.Pace);
        var still = await FeedBench.StillOfAsync(opening);
        bool waits = await CameraBench.IsStillWaitingAsync(asked);
        feed.SetLight(hasSettled: true, brightness: 0.1);
        await bench.RunOnAsync(FeedBench.Pace);

        Assert.Multiple(async () =>
        {
            Assert.That(isPassedOver, Is.True, "the opening was given a black picture");
            Assert.That(still.IsLightUnsettled, Is.True);
            Assert.That(proved.IsLightUnsettled, Is.True);
            Assert.That(waits, Is.True, "a single photo was given in the wrong light");
            Assert.That((await FeedBench.StillOfAsync(asked)).IsLightUnsettled, Is.False);
            Assert.That(bench.Port.Openings, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// A camera that starts very fast sends its first picture within an exposure of the call, and that one counts for
    /// nobody. The opening is given the next one, which is marked by what the camera said of that very picture.
    /// </summary>
    [Test]
    public async Task APictureTooSoonAfterTheCall_IsPassedOver_AndTheNextIsMarkedByItsOwnLight([Values] bool settles)
    {
        var bench = new FeedBench();
        long called = bench.Clock.GetTimestamp();
        var opening = bench.Hardware.OpenAsync(CancellationToken.None);
        var feed = await bench.FeedAsync(1);
        feed.GoQuiet();
        bench.Clock.Advance(FeedBench.Pace);
        long counts = bench.After(called, FeedLimits.Provisional.LongestExposure);

        feed.SetLight(hasSettled: false, brightness: 0.1);
        feed.SendTakenAt(counts - 1);
        await FeedBench.AssertBecomesAsync(() => bench.Port.HasDealtWith(1), "the reader stopped reading");
        bool isPassedOver = await CameraBench.IsStillWaitingAsync(opening);
        feed.SetLight(settles, brightness: 0.1);
        feed.SendTakenAt(counts);
        var still = await FeedBench.StillOfAsync(opening);

        Assert.That(isPassedOver, Is.True, "the opening was given a picture from too soon after its call");
        Assert.That(still.IsLightUnsettled, Is.EqualTo(!settles));
    }

    /// <summary>
    /// A place so dark that every picture stays black gives the opening its picture 2 s after the first, marked, and
    /// nobody loses the camera over it.
    /// </summary>
    [Test]
    public async Task ADarkPlace_StillGivesAPicture_Marked()
    {
        var bench = new FeedBench();
        var opening = bench.Hardware.OpenAsync(CancellationToken.None);
        (await bench.FeedAsync(1)).SetLight(hasSettled: false, brightness: 0);

        await bench.RunOnAsync(TimeSpan.FromSeconds(2));
        bool waited = await CameraBench.IsStillWaitingAsync(opening);
        await bench.RunOnAsync(FeedBench.Pace);
        var still = await FeedBench.StillOfAsync(opening);
        var asked = bench.AskAsync();
        await bench.RunOnAsync(FeedBench.Pace);

        Assert.That(waited, Is.True, "it was given before the 2 s were over");
        Assert.That(still.IsLightUnsettled, Is.True);
        Assert.That((await FeedBench.StillOfAsync(asked)).IsLightUnsettled, Is.True);
        Assert.That(bench.Hardware.Lost, Is.Null);
    }

    /// <summary>
    /// The driver hands on whether the light had settled, so whoever asks it for a picture can tell a poor one.
    /// </summary>
    [Test]
    public async Task TheDriversPicture_SaysWhetherTheLightHadSettled([Values] bool settles)
    {
        var bench = new FeedBench();
        var opening = bench.Hardware.OpenAsync(CancellationToken.None);
        (await bench.FeedAsync(1)).SetLight(settles, brightness: 0);
        var qualifying = bench.Driver.QualifyAsync(CancellationToken.None);
        await bench.RunOnAsync(TimeSpan.FromSeconds(2));
        await bench.RunOnAsync(FeedBench.Pace);
        Assert.That(await CameraBench.OutcomeOfAsync(Task.WhenAll(opening, qualifying)), Is.Null, "it didn't open");

        var asked = bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
        await bench.RunOnAsync(FeedBench.Pace);

        Assert.That((await asked.WaitAsync(TimeSpan.FromSeconds(10))).IsLightUnsettled, Is.EqualTo(!settles));
    }

    /// <summary>
    /// A black picture goes to nobody, and still says how warm the camera is. One that is too hot closes
    /// the camera as too hot at once, and not only once the light has settled.
    /// </summary>
    [Test]
    public async Task APictureThatIsTooHot_ClosesTheCamera_ThoughItsLightNeverSettled()
    {
        var bench = new FeedBench();
        var opening = bench.Hardware.OpenAsync(CancellationToken.None);
        var feed = await bench.FeedAsync(1);
        feed.SetLight(hasSettled: false, brightness: 0);
        feed.SetSensorCelsius(60);

        bench.Clock.Advance(FeedBench.Pace);

        Assert.That(await CameraBench.OutcomeOfAsync(opening), CameraBench.FailedAsTheModule(PartReason.Overheated));
        Assert.That(bench.Heat.JudgeNow(), Is.EqualTo(HeatStage.Stopped));
    }

    /// <summary>
    /// A camera that goes quiet while its light still settles is found within the short time of an open camera, never
    /// the long one of an opening.
    /// </summary>
    [Test]
    public async Task ACameraThatGoesQuietWhileItSettles_IsFoundSoon()
    {
        var bench = new FeedBench();
        var opening = bench.Hardware.OpenAsync(CancellationToken.None);
        var feed = await bench.FeedAsync(1);
        feed.SetLight(hasSettled: false, brightness: 0);
        await bench.RunOnAsync(FeedBench.Pace);
        feed.GoQuiet();

        bench.Clock.Advance(FeedLimits.Provisional.LongestQuiet);

        Assert.That(await FeedBench.CauseOfAsync(opening), Is.EqualTo(CameraCause.TimedOut));
        Assert.That(bench.Port.Programs, Is.Zero);
    }

    /// <summary>
    /// The look for another camera program takes nothing from the opening's own time, and what it finds fails the
    /// opening with nothing started.
    /// </summary>
    [Test]
    public async Task TheLookForAnotherProgram_IsNoPartOfTheOpeningsTime([Values] bool somebodyIsThere)
    {
        var bench = new FeedBench();
        bench.Port.HoldTheLook();
        var opening = bench.Hardware.OpenAsync(CancellationToken.None);
        await FeedBench.AssertComesAsync(bench.Port.LookReached, "nobody looked");

        bench.Clock.Advance(FeedLimits.Provisional.LongestOpening);
        bool waited = await CameraBench.IsStillWaitingAsync(opening);
        bench.Port.EndTheLook(somebodyIsThere ? new CaptureFailedException(CameraCause.HeldElsewhere) : null);

        Assert.That(waited, Is.True, "the look was counted in the opening's time");
        if (somebodyIsThere)
        {
            Assert.That(await FeedBench.CauseOfAsync(opening), Is.EqualTo(CameraCause.HeldElsewhere));
            Assert.That(bench.Port.Openings, Is.Zero);
            return;
        }

        await bench.FinishOpeningAsync(opening, opening: 1);
    }

    /// <summary>A camera that is closed while somebody still looks opens nothing, and the closing comes back.</summary>
    [Test]
    public async Task ACameraStoppedDuringTheLook_OpensNothing()
    {
        var bench = new FeedBench();
        bench.Port.HoldTheLook();
        var opening = bench.Hardware.OpenAsync(CancellationToken.None);
        await FeedBench.AssertComesAsync(bench.Port.LookReached, "nobody looked");

        var stopping = bench.Hardware.StopAsync();

        Assert.That(await CameraBench.OutcomeOfAsync(stopping), Is.Null);
        Assert.That(await CameraBench.OutcomeOfAsync(opening), Is.TypeOf<InvalidOperationException>());
        Assert.That(bench.Port.Openings, Is.Zero);
    }
}
