using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat.Watch;
using Nagwag.Devices.Drivers.Tests.Camera.Fakes;
using Nagwag.Devices.Drivers.Tests.Camera.Feed;
using Nagwag.Devices.Drivers.Tests.Camera.Heat.Watch;
using Nagwag.Devices.Drivers.Tests.Camera.Notes;
using Nagwag.Devices.Drivers.Tests.Clocks;
using Nagwag.Devices.Emulators.Board;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Camera.Heat;
using Nagwag.Devices.Emulators.Head;

namespace Nagwag.Devices.Drivers.Tests.Camera.Watching;

/// <summary>
/// The camera's driver with the watch it starts and ends by itself, over a camera that can stay open and pretend
/// thermometers. No service is there, and nobody but the driver ever starts that watch.
/// </summary>
internal sealed class WatchedCamera
{
    /// <summary>How far apart two rounds of the watch begin.</summary>
    private static readonly TimeSpan Round = TimeSpan.FromSeconds(10);

    /// <summary>How soon after a round an open camera that got too hot is told to close.</summary>
    private static readonly TimeSpan SoonAfter = TimeSpan.FromSeconds(1);

    /// <summary>How long real time is given for what the test has already decided to happen.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    private readonly long _madeAt;

    /// <summary>A camera nobody has qualified yet, at 0 seconds, beside a Pi that says 50.</summary>
    public WatchedCamera()
    {
        _madeAt = Clock.GetTimestamp();
        Port = new WatchedFeedPort(Clock);
        Heat = new CameraHeat(HeatLimits.Highest, Clock);
        Watch = new HeatWatch(Heat, new PiTemperatureReader(Pi, Clock), Power, Clock);
        Hardware = new FedCameraHardware(Port, Stills, Heat, FeedLimits.Provisional, Clock);
        Looked = new HookedCamera(Hardware);
        Driver = new CameraDriver(Looked, Watch, Journal, Clock);
        Journal.Follow(Driver);
    }

    /// <summary>The clock everything here is on.</summary>
    public SteppedClock Clock { get; } = new();

    /// <summary>The thermometer in the Pi's chip.</summary>
    public PretendPiThermometer Pi { get; } = new();

    /// <summary>The switch of the camera's power, which is off until a test shows it on.</summary>
    public PretendCameraPower Power { get; } = new();

    /// <summary>The open camera's port.</summary>
    public WatchedFeedPort Port { get; }

    /// <summary>The camera's single stills.</summary>
    public PretendCameraHardware Stills { get; } = new();

    /// <summary>What the camera and the watch tell of its heat.</summary>
    public CameraHeat Heat { get; }

    /// <summary>The watch, which only the driver starts.</summary>
    public HeatWatch Watch { get; }

    /// <summary>The camera itself.</summary>
    public FedCameraHardware Hardware { get; }

    /// <summary>That camera as its driver looks at it, where a test can make a look break.</summary>
    public HookedCamera Looked { get; }

    /// <summary>The driver's log.</summary>
    public RecordingCameraJournal Journal { get; } = new();

    /// <summary>The driver under test.</summary>
    public CameraDriver Driver { get; }

    /// <summary>What was asked of the camera so far: how many single stills, and how many openings.</summary>
    public (int Stills, int Openings) Used => (Stills.StillsStarted, Port.Openings);

    /// <summary>
    /// A camera that qualified and is at rest, at half a second. Its first round had found it cool before the start's
    /// photo, so the start opened it for that one picture and closed it again.
    /// </summary>
    public static async Task<WatchedCamera> QualifiedAsync()
    {
        var camera = new WatchedCamera();
        var qualifying = camera.Driver.QualifyAsync(CancellationToken.None);
        await FeedBench.AssertComesAsync(camera.Port.OpenedAsync(1), "the start never opened the camera");

        camera.Clock.Advance(FeedBench.Pace);
        Assert.That(await CameraBench.OutcomeOfAsync(qualifying), Is.Null, "the driver didn't qualify");
        camera.Port.ForgetClosings();
        return camera;
    }

    /// <summary>The same camera opened to stay open, another half a second later, with its feed.</summary>
    public static async Task<(WatchedCamera Camera, PretendCameraFeed Feed)> OpenAsync()
    {
        var camera = await QualifiedAsync();
        camera.Power.Show(CameraPowerStatus.On);
        var opening = camera.Hardware.OpenAsync(CancellationToken.None);
        var opened = camera.Port.OpenedAsync(2);
        await FeedBench.AssertComesAsync(opened, "the camera was never opened");

        camera.Clock.Advance(FeedBench.Pace);
        Assert.That(await CameraBench.OutcomeOfAsync(opening), Is.Null, "the camera didn't open");
        return (camera, await opened);
    }

    /// <summary>
    /// Lets picture after picture come until the last one before the next round of the watch, each dealt with before
    /// the next.
    /// </summary>
    public async Task RunOnToJustBeforeTheNextRoundAsync()
    {
        while (UntilTheNextRound > FeedBench.Pace)
        {
            int read = Port.PicturesRead + 1;
            Clock.Advance(FeedBench.Pace);
            await WatchBench.AssertBecomesAsync(() => Port.HasDealtWith(read), "the reader stopped reading");
        }
    }

    /// <summary>Moves the clock to the moment the next round of the watch begins, and waits for nothing.</summary>
    public void MoveToTheNextRound() => Clock.Advance(UntilTheNextRound);

    /// <summary>
    /// Moves the clock to the next round and gives its look at the camera's power, which goes on once the test lets it.
    /// What the round does after that look is never done on the test's own thread, so a round that waited for the log
    /// would fail the test, and never hang it.
    /// </summary>
    public async Task<HungCall> BeginTheNextRoundAsync()
    {
        // The round begins on this thread. While its look has no answer, it can only go on on another one.
        var look = Power.HangRead();
        MoveToTheNextRound();
        await WatchBench.ReachAsync(look);
        return look;
    }

    /// <summary>Goes through the next round of the watch, and waits until it has ended.</summary>
    public async Task GoThroughTheNextRoundAsync()
    {
        MoveToTheNextRound();
        await AssertRoundEndsAsync();
    }

    /// <summary>
    /// Sees the open camera told to close by the check that comes within a second from now, and then its program gone.
    /// </summary>
    public async Task AssertClosesNowAsync()
    {
        long since = Clock.GetTimestamp();
        long patientSince = TimeProvider.System.GetTimestamp();
        while (!Port.ClosingReached.IsCompleted && TimeProvider.System.GetElapsedTime(patientSince) < Patience)
        {
            // Its pictures go on coming, and each is dealt with before the next.
            if (Clock.GetElapsedTime(since) < SoonAfter) Port.TryMoveOn(FeedBench.Pace);
            await Task.Yield();
        }

        Assert.That(Port.ClosingReached.IsCompleted, Is.True, "the camera is open still");
        await WatchBench.AssertBecomesAsync(() => Port.Programs == 0, "its program is there still");
    }

    /// <summary>What the driver says of the module now.</summary>
    public async Task<PartHealth> ModuleAsync()
    {
        var health = await Driver.CheckHealthAsync(CancellationToken.None);
        return health.Single(answer => answer.Part == DevicePart.CameraModule);
    }

    /// <summary>Asks the driver for a usual picture.</summary>
    public Task AskForAPhotoAsync() => Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);

    /// <summary>Waits until a round has ended that began at the last beat of the watch.</summary>
    public Task AssertRoundEndsAsync()
    {
        var beganAt = TimeSpan.FromTicks(Now.Ticks - Now.Ticks % Round.Ticks);
        return WatchBench.AssertBecomesAsync(
            () => Heat.LastRoundEndedAt is { } ended && Clock.GetElapsedTime(_madeAt, ended) >= beganAt,
            $"no round of the watch ended at {Now.TotalSeconds} s");
    }

    /// <summary>How long until the next round of the watch begins.</summary>
    public TimeSpan UntilTheNextRound => Round - TimeSpan.FromTicks(Now.Ticks % Round.Ticks);

    /// <summary>How long the test has run, by its clock.</summary>
    private TimeSpan Now => Clock.GetElapsedTime(_madeAt);
}
