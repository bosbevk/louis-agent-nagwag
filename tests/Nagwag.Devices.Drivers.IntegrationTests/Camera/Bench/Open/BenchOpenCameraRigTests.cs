using Nagwag.Devices.Drivers.IntegrationTests.Bench;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Fakes;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Measurements;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Vitals;
using Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench.Open.Holding;
using Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench.Open.Watching;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Settings.Feed;
using NUnit.Framework.Interfaces;

namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench.Open;

/// <summary>
/// A hold of the open camera writes down what the camera gave and always closes it, whether it stayed open to the end,
/// grew too warm or broke. All of it is tried on a pretend camera.
/// </summary>
[Category("Integration")]
public sealed class BenchOpenCameraRigTests
{
    /// <summary>A hold short enough for a test, with one moment written down on its way.</summary>
    private static readonly TimeSpan Length = TimeSpan.FromSeconds(40);

    /// <summary>How far apart the pretend camera's pictures are.</summary>
    private static readonly TimeSpan Pace = TimeSpan.FromMilliseconds(500);

    private BenchCaseScene _scene = null!;

    /// <summary>Whether the camera was closed when the hold ended, before the rig's own stop could close it.</summary>
    private bool _wasClosedByTheHold;

    /// <summary>What stands around the rig built last, or the next one.</summary>
    private static StagedOpenCameraRig.Stage Around => StagedOpenCameraRig.Current;

    /// <summary>A pretend camera on the clock its case is on, and nobody on its nodes.</summary>
    [SetUp]
    public void SetTheScene()
    {
        _scene = new BenchCaseScene();
        _wasClosedByTheHold = false;
        StagedOpenCameraRig.Current = new StagedOpenCameraRig.Stage(_scene.Clock);
    }

    /// <summary>Takes the planted processes away.</summary>
    [TearDown]
    public void ClearTheScene() => _scene.Dispose();

    /// <summary>It drives the same part as the single photos' rig, and waits as long as the service would.</summary>
    [Test]
    public void TheRig_IsTheCameras_WithTheServicesDeadlines() => Assert.Multiple(() =>
    {
        Assert.That(BenchOpenCameraRig.Part, Is.EqualTo(BenchPart.Camera));
        Assert.That(BenchOpenCameraRig.QualifyDeadline, Is.EqualTo(new CameraFeedOptions().OpeningDeadline));
        Assert.That(BenchOpenCameraRig.StopDeadline, Is.EqualTo(BenchCameraRig.StopDeadline));
        Assert.That(BenchOpenCameraRig.WholeCheckDeadline, Is.GreaterThan(BenchOpenCameraRig.QualifyDeadline));
    });

    /// <summary>
    /// A rig over the board's own camera can be built and stopped on a machine that has none, since no program is
    /// started before it proves its hardware.
    /// </summary>
    [Test]
    public async Task ARealRigThatWasOnlyBuilt_CanBeStopped()
    {
        var rig = new BenchOpenCameraRig();

        await AssertItEndsAsync(rig.StopAsync(CancellationToken.None), "the rig stops");

        Assert.That(rig.HasCallsRunning, Is.False);
    }

    /// <summary>
    /// A camera that stays open passes its case, and every number of the hold is written down with it closed again.
    /// </summary>
    [Test]
    public async Task AHoldToItsEnd_Passes_AndWritesItsNumbers()
    {
        var running = StartAHold();
        await ProveAsync();
        var camera = await OpenAsync();
        await PlayAsync(camera, running);
        var result = await _scene.InTimeAsync(running);

        Assert.That((result.Status, result.Message), Is.EqualTo((TestStatus.Passed, "")));
        Assert.Multiple(() =>
        {
            Assert.That(Observed("pictures"), Is.EqualTo(Row("pictures").Expected).And.GreaterThanOrEqualTo(80));
            Assert.That(Observed("longest gap"), Is.EqualTo(500));
            Assert.That(Observed("usual picture"), Is.Positive);
            Assert.That((Observed("lightest picture"), Observed("heaviest picture")),
                Is.EqualTo((Observed("usual picture"), Observed("usual picture"))));
            Assert.That((Observed("first picture after"), Observed("light settled after")), Is.EqualTo((500, 500)));
            Assert.That(Observed("minutes to 45 C"), Is.Null, "it never got that warm");
            Assert.That(_scene.Rows.Count(row => row.Instrument == "camera"), Is.EqualTo(3), "moments");
            Assert.That(_scene.Rows.Where(row => row.Instrument == "camera").Select(row => row.Observed),
                Is.All.EqualTo(40));
            Assert.That(_scene.Rows.Select(row => row.Instrument), Is.SupersetOf(new[]
            {
                "pictures so far", "Pi beside the camera", "handles", "handles at the start", "handles at the end",
                "MemAvailable at the start", "MemAvailable at the end", "runner memory at the start",
                "runner memory at the end"
            }));
            Assert.That(_wasClosedByTheHold, "the hold closed the camera itself");
            Assert.That(Around.Owned.IsDone, "the hardware is let go");
        });
    }

    /// <summary>
    /// A camera that grows too warm is closed by its own heat rule. The hold ends there with its numbers, and settles
    /// nothing.
    /// </summary>
    [Test]
    public async Task ACameraThatGrowsTooWarm_EndsTheHoldThere_AndSettlesNothing()
    {
        var running = StartAHold();
        await ProveAsync();
        var camera = await OpenAsync();
        await StepAsync(camera);
        camera.SetSensorCelsius(60);
        await PlayAsync(camera, running);
        var result = await _scene.InTimeAsync(running);

        Assert.That((result.Status, result.Message),
            Is.EqualTo((TestStatus.Inconclusive,
                "it grew too warm, so the heat rule closed the camera before the time was over")));
        Assert.That(PictureTally.Marks.Select(mark => Observed($"minutes to {mark} C")), Is.All.Not.Null);
        Assert.That(Observed("held"), Is.LessThan(0.5m), "minutes held");
    }

    /// <summary>A camera whose program dies under it fails the case, and the numbers so far are kept.</summary>
    [Test]
    public async Task ACameraThatBreaks_FailsTheHold_AndKeepsItsNumbers()
    {
        var running = StartAHold();
        await ProveAsync();
        var camera = await OpenAsync();
        await StepAsync(camera);
        camera.Die();
        var result = await _scene.InTimeAsync(running);

        result.AssertFailedSaying("the camera closed before the time was over: ExitFailed");
        Assert.That(Observed("pictures"), Is.Positive);
    }

    /// <summary>A call-off closes the camera too, and nothing of it outlives the hold.</summary>
    [Test]
    public async Task AHoldThatIsCalledOff_ClosesTheCamera()
    {
        using var callOff = new CancellationTokenSource();
        var running = StartAHold(callOff.Token);
        await ProveAsync();
        await OpenAsync();
        await callOff.CancelAsync();
        await _scene.InTimeAsync(running);

        Assert.That(_wasClosedByTheHold);
        Assert.That(Observed("pictures"), Is.Positive);
    }

    /// <summary>Starts a case that holds the staged camera open.</summary>
    private Task<BenchCaseScene.Result> StartAHold(CancellationToken cancellationToken = default)
    {
        string proc = _scene.Planted.PathOf("proc");
        var rows = new HoldRows(_scene.KeepRow, new PiVitalsReader(Path.GetDirectoryName(proc)!, []),
            new OpenHandles(proc, PlantedProcesses.Runner), _scene.Clock);
        return _scene.StartAsync<StagedOpenCameraRig>(HoldAsync, cancellationToken);

        async Task HoldAsync(CancellationToken token)
        {
            var request = new HoldRequest(Length, KeepsPictures: false);
            try
            {
                await new OpenCameraHold(Around.Rig!.Watched, request, rows, kept: null).RunAsync(token);
            }
            finally
            {
                _wasClosedByTheHold = Around.Rig!.Watched.Port.Newest!.Over.IsCompleted;
            }
        }
    }

    /// <summary>Lets the proof have the picture it opens the camera for.</summary>
    private async Task ProveAsync() => await FirstPictureAsync(opening: 1);

    /// <summary>Lets the hold open the camera, and gives it once its first picture has come.</summary>
    private Task<PretendCameraFeed> OpenAsync() => FirstPictureAsync(opening: 2);

    /// <summary>The camera at that opening, once it was made and its first picture was sent.</summary>
    private async Task<PretendCameraFeed> FirstPictureAsync(int opening)
    {
        var feed = await Around.Port.OpenedAsync(opening).WaitAsync(WaitedClock.Patience);
        await StepAsync(feed);
        return feed;
    }

    /// <summary>Lets the pictures come one by one until the hold is over.</summary>
    private async Task PlayAsync(PretendCameraFeed feed, Task running)
    {
        for (int sent = 0; sent < 2 * Length / Pace && !running.IsCompleted; sent++) await StepAsync(feed);
    }

    /// <summary>
    /// Lets one picture come and waits until it was counted, or until the camera is closed and none is counted again.
    /// </summary>
    private async Task StepAsync(PretendCameraFeed feed)
    {
        var opening = Around.Rig!.Watched.Port.Newest!;
        _scene.Clock.Advance(Pace);
        long startedAt = TimeProvider.System.GetTimestamp();
        while (opening.Tally.SoFar.Pictures < feed.PicturesSent && !opening.Over.IsCompleted
               && TimeProvider.System.GetElapsedTime(startedAt) < WaitedClock.Patience)
            await Task.Yield();

        // The code behind the picture runs on other threads, so it gets a moment to begin its next wait.
        await Task.Delay(1);
    }

    /// <summary>What was seen of this instrument.</summary>
    private decimal? Observed(string instrument) => Row(instrument).Observed;

    /// <summary>The one row of this instrument.</summary>
    private MeasurementRow Row(string instrument) => _scene.Rows.Single(row => row.Instrument == instrument);

    /// <summary>Waits for work that should end. A hang fails here by its name.</summary>
    private static async Task AssertItEndsAsync(Task work, string what)
    {
        await Task.WhenAny(work, Task.Delay(WaitedClock.Patience)).ConfigureAwait(false);

        Assert.That(work.IsCompleted, $"in time, {what}");
        await work.ConfigureAwait(false);
    }
}
