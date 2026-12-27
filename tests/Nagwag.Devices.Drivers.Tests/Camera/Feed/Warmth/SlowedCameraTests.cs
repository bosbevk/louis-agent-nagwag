using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Tests.Camera.Fakes;
using Nagwag.Devices.Drivers.Tests.Camera.Pace;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Warmth;

/// <summary>
/// A camera that could be open and is too warm for it goes on in single photos, a trial's too. That it isn't opened is
/// no failure of it.
/// </summary>
public sealed class SlowedCameraTests
{
    /// <summary>What is asked of the driver.</summary>
    public enum Ask
    {
        /// <summary>A photo.</summary>
        Photo,

        /// <summary>The trial that a failed still owes.</summary>
        TrialAfterAFailure,

        /// <summary>The trial that a lost open camera owes.</summary>
        TrialAfterALoss
    }

    /// <summary>What a camera that is too warm to be open says of itself.</summary>
    private static readonly PartHealth Slowed =
        new(DevicePart.CameraModule, PartCondition.Degraded, PartReason.Overheated);

    /// <summary>
    /// Too warm, each of them takes one single still and opens nothing, and nothing is held against the camera then,
    /// not the older loss either.
    /// </summary>
    [Test]
    public async Task TooWarm_EachTakesOneSingleStill([Values] Ask ask)
    {
        var bench = await OwingAsync(ask);
        var (stills, openings) = (bench.Stills.StillsStarted, bench.Port.Openings);
        bench.Pi.Say(70);

        var heard = await CameraBench.OutcomeOfAsync(AskAsync(bench, ask));

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(heard, Is.Null);
            Assert.That((bench.Stills.StillsStarted, bench.Port.Openings), Is.EqualTo((stills + 1, openings)));
            Assert.That(await bench.ModuleAsync(), Is.EqualTo(Slowed));
            Assert.That(bench.Hardware.Lost, Is.Null);
        });
    }

    /// <summary>Cool, the same trials open the camera and take no single still.</summary>
    [Test]
    public async Task Cool_ATrialOpensTheCamera([Values(Ask.TrialAfterAFailure, Ask.TrialAfterALoss)] Ask ask)
    {
        var bench = await OwingAsync(ask);
        var (stills, openings) = (bench.Stills.StillsStarted, bench.Port.Openings);

        await bench.FinishOpeningAsync(AskAsync(bench, ask), opening: 2);

        await Assert.MultipleAsync(async () =>
        {
            Assert.That((bench.Stills.StillsStarted, bench.Port.Openings), Is.EqualTo((stills, openings + 1)));
            Assert.That(await bench.ModuleAsync(), Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
        });
    }

    /// <summary>
    /// Somebody asks to open a camera that is too warm. It is refused, nothing is opened, and the health says what it
    /// said before: nothing failed, so no trial is owed, ever.
    /// </summary>
    [Test]
    public async Task OpeningIt_IsRefused_AndIsNoFailure()
    {
        var bench = await FeedBench.RestingAsync();
        bench.Pi.Say(70);

        var heard = await CameraBench.OutcomeOfAsync(bench.Hardware.OpenAsync(CancellationToken.None));
        bench.Clock.Advance(CameraModuleState.FailureHoldOff * 2);

        Assert.That(heard, OpenCameraWatch.KeptClosed());
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(Slowed));
        Assert.That((bench.Port.Openings, bench.Stills.StillsStarted, bench.Driver.IsTrialDue),
            Is.EqualTo((1, 0, false)));
        OpenCameraWatch.AssertNothingWentWrong(bench);
    }

    /// <summary>
    /// A photo waits on the open camera as it turns too warm, while another call missed its deadline and the camera has
    /// rested for that. The refusal begins no rest of its own, so the trial is due as soon as the ten seconds after the
    /// closing are over.
    /// </summary>
    [Test]
    public async Task ARefusedPhoto_BeginsNoRest()
    {
        var (bench, _) = await FeedBench.QualifiedAsync();
        await bench.RunOnAsync(CameraModuleState.FailureHoldOff);
        var photo = bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
        bench.Driver.KeepTimeout([DevicePart.CameraModule]);

        bench.Pi.Say(70);
        bench.Clock.Advance(FeedBench.Pace);
        var heard = await CameraBench.OutcomeOfAsync(photo);
        await OpenCameraWatch.AssertGoneAsync(bench);
        bench.Clock.Advance(SlowedPhotos.Rest - TimeSpan.FromTicks(1));
        bool dueATickBefore = bench.Driver.IsTrialDue;
        bench.Clock.Advance(TimeSpan.FromTicks(1));

        Assert.That(heard, SlowedPhotos.TooSoon(10));
        Assert.That((dueATickBefore, bench.Driver.IsTrialDue), Is.EqualTo((false, true)));
    }

    /// <summary>
    /// A driver over a camera that tells one heat, given a watch over another, would let its photos by on what nobody
    /// told it. It can't be made.
    /// </summary>
    [Test]
    public void TheDriver_TakesOnlyTheCamerasOwnHeat()
    {
        var bench = new FeedBench();
        var another = QuietWatch.BuildOver(new CameraHeat(HeatLimits.Highest, bench.Clock));

        Assert.That(() => new CameraDriver(bench.Hardware, another, bench.Journal, bench.Clock),
            Throws.ArgumentException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("watch"));
    }

    /// <summary>A camera at rest that owes this, its rest over.</summary>
    private static async Task<FeedBench> OwingAsync(Ask ask)
    {
        if (ask is Ask.TrialAfterALoss)
        {
            var (lost, feed) = await FeedBench.QualifiedAsync();
            feed.Die();
            await lost.AssertLostAsync();
            lost.Clock.Advance(CameraModuleState.FailureHoldOff);
            return lost;
        }

        var bench = await FeedBench.RestingAsync();
        if (ask is Ask.Photo)
        {
            // A slowed camera rests after its start's own photo too.
            bench.Clock.Advance(SlowedPhotos.Rest);
            return bench;
        }

        bench.Stills.Fail(CameraCause.ExitFailed);
        Assert.That(await CameraBench.OutcomeOfAsync(AskAsync(bench, Ask.Photo)), Is.Not.Null);
        bench.Stills.Mend();
        bench.Clock.Advance(CameraModuleState.FailureHoldOff);
        return bench;
    }

    /// <summary>Asks this of the driver.</summary>
    private static Task AskAsync(FeedBench bench, Ask ask) => ask is Ask.Photo
        ? bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None)
        : bench.Driver.TakeTrialAsync(CancellationToken.None);
}
