using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Tests.Camera.Fakes;
using Nagwag.Devices.Drivers.Tests.Camera.Feed.Bench;
using Nagwag.Devices.Drivers.Tests.Camera.Feed.Resting;
using Nagwag.Devices.Drivers.Tests.Camera.Heat.Rigs;
using Nagwag.Devices.Drivers.Tests.Camera.Notes;
using Nagwag.Devices.Drivers.Tests.Clocks;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed;

/// <summary>
/// The camera over the pretend feed and the pretend single stills, with the camera's driver on top of it or on those
/// single stills alone, on a clock whose time of day and whose steady count can part.
/// </summary>
internal sealed class FeedBench
{
    /// <summary>How far apart the pretend feed's pictures are.</summary>
    public static readonly TimeSpan Pace = TimeSpan.FromMilliseconds(500);

    /// <summary>How long real time is given for something the test has already decided to happen.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    private readonly DrivenCamera _camera;

    /// <summary>A camera nobody opened yet, and its driver on this one of the two.</summary>
    public FeedBench(DrivenCamera camera = DrivenCamera.ThatCanStayOpen)
    {
        _camera = camera;
        Port = new WatchedFeedPort(Clock);
        WatchedStills = new WatchedStills(Stills, Port);
        Heat = new CameraHeat(HeatLimits.Highest, Clock);
        Pi = new SteadyPi(Heat, Clock);
        Hardware = new FedCameraHardware(Port, WatchedStills, Heat, FeedLimits.Provisional, Clock);
        ICameraHardware driven = camera is DrivenCamera.OfSingleStills ? Stills : Hardware;
        Driver = new CameraDriver(driven, QuietWatch.BuildOver(Heat), Journal, Clock);
        Journal.Follow(Driver);
    }

    /// <summary>The clock everything here is on.</summary>
    public SteppedClock Clock { get; } = new();

    /// <summary>The pretend feed's port, which counts what is asked of it.</summary>
    public WatchedFeedPort Port { get; }

    /// <summary>The pretend single stills, which the test holds, fails and counts.</summary>
    public PretendCameraHardware Stills { get; } = new();

    /// <summary>How many single stills and how many openings there were so far.</summary>
    public (int Stills, int Openings) Started => (Stills.StillsStarted, Port.Openings);

    /// <summary>Those same stills as the camera reaches them, watched beside its other program.</summary>
    public WatchedStills WatchedStills { get; }

    /// <summary>What the camera told of its heat, which the driver was given too.</summary>
    public CameraHeat Heat { get; }

    /// <summary>The Pi beside it, which that heat hears of and is cool until a test warms it.</summary>
    public SteadyPi Pi { get; }

    /// <summary>The camera that can stay open, at rest until something opens it.</summary>
    public FedCameraHardware Hardware { get; }

    /// <summary>Every note the driver sent, in order.</summary>
    public RecordingCameraJournal Journal { get; } = new();

    /// <summary>The camera's driver, over that one or over the single stills alone.</summary>
    public CameraDriver Driver { get; }

    /// <summary>A camera opened and kept open, with the driver not asked yet, and its feed.</summary>
    public static async Task<(FeedBench Bench, PretendCameraFeed Feed)> OpenAsync()
    {
        var bench = new FeedBench();
        var feed = await bench.FinishOpeningAsync(bench.Hardware.OpenAsync(CancellationToken.None), opening: 1);
        return (bench, feed);
    }

    /// <summary>A camera kept open whose driver has qualified over it, and its feed.</summary>
    public static async Task<(FeedBench Bench, PretendCameraFeed Feed)> QualifiedAsync()
    {
        var (bench, feed) = await OpenAsync();
        var qualifying = bench.Driver.QualifyAsync(CancellationToken.None);
        bench.Clock.Advance(Pace);
        Assert.That(await CameraBench.OutcomeOfAsync(qualifying), Is.Null, "the driver didn't qualify");
        return (bench, feed);
    }

    /// <summary>
    /// A camera at rest whose driver has qualified over it: by the one opening its check made, or by one still.
    /// </summary>
    public static async Task<FeedBench> RestingAsync(DrivenCamera camera = DrivenCamera.ThatCanStayOpen)
    {
        var bench = new FeedBench(camera);
        await bench.ProveAsync(bench.Driver.QualifyAsync(CancellationToken.None), opening: 1);
        return bench;
    }

    /// <summary>
    /// Sees this proof of a cool camera end well: by this opening, counting from one, or by a still of a camera that
    /// takes nothing else.
    /// </summary>
    public async Task ProveAsync(Task proof, int opening)
    {
        if (_camera is DrivenCamera.ThatCanStayOpen)
            await FinishOpeningAsync(proof, opening);
        else
            Assert.That(await CameraBench.OutcomeOfAsync(proof), Is.Null, "the still that proves the camera");
    }

    /// <summary>
    /// Waits for the feed this opening gives, counting from one, lets its first picture come and sees the call that
    /// opened it end well.
    /// </summary>
    public async Task<PretendCameraFeed> FinishOpeningAsync(Task opener, int opening)
    {
        var feed = await FeedAsync(opening);
        Clock.Advance(Pace);
        Assert.That(await CameraBench.OutcomeOfAsync(opener), Is.Null, "the camera didn't open");
        return feed;
    }

    /// <summary>
    /// Lets this much time pass over an open camera, a picture at a time and each one read before the next, since a
    /// clock that runs ahead of the reader makes a camera that sends look quiet.
    /// </summary>
    public async Task RunOnAsync(TimeSpan time)
    {
        int read = Port.PicturesRead;
        for (var passed = Pace; passed <= time; passed += Pace)
        {
            Clock.Advance(Pace);
            read++;
            await AssertBecomesAsync(() => Port.HasDealtWith(read), "the reader stopped reading");
        }
    }

    /// <summary>
    /// Lets picture after picture come until this has ended, for a test that can't tell which one it waits for. The
    /// clock never moves past a picture nobody has read, and stands still while no camera is there to send one.
    /// </summary>
    public async Task SendPicturesUntilAsync(Task ended)
    {
        while (!ended.IsCompleted)
            await AssertBecomesAsync(() => ended.IsCompleted || Port.TryMoveOn(Pace),
                "no camera came to wait for its next picture, and the call never ended");
    }

    /// <summary>
    /// Lets this much time pass over a camera that sends only pictures taken at this timestamp, often enough never to
    /// look quiet, and each one read before the next.
    /// </summary>
    public async Task RunOnWithOldPicturesAsync(PretendCameraFeed feed, long takenAt, TimeSpan time)
    {
        feed.GoQuiet();
        int read = Port.PicturesRead;
        for (var left = time; left > TimeSpan.Zero; left -= Pace)
        {
            Clock.Advance(left < Pace ? left : Pace);
            feed.SendTakenAt(takenAt);
            read++;
            await AssertBecomesAsync(() => Port.HasDealtWith(read), "the reader stopped reading");
        }
    }

    /// <summary>Waits until the camera is lost, failing when it isn't in real time.</summary>
    public Task AssertLostAsync() => AssertBecomesAsync(() => Hardware.Lost is not null, "the loss was never kept");

    /// <summary>The pretend feed that opening gave, failing if none comes in real time.</summary>
    public async Task<PretendCameraFeed> FeedAsync(int opening)
    {
        var opened = Port.OpenedAsync(opening);
        await AssertComesAsync(opened, $"opening {opening} never gave a feed");
        return await opened;
    }

    /// <summary>Asks the camera itself for a usual picture.</summary>
    public Task<CameraStill> AskAsync(CancellationToken cancellationToken = default) =>
        Hardware.CaptureStillAsync(PictureRequest.Usual, cancellationToken);

    /// <summary>Asks this of the camera itself.</summary>
    public Task<CameraStill> AskAsync(Question question) => question switch
    {
        Question.Proof => Hardware.ProveAsync(CancellationToken.None),
        Question.Opening => Hardware.OpenAsync(CancellationToken.None),
        _ => AskAsync()
    };

    /// <summary>Looks at the camera's power once, as a round of the watch over it does, and finds this.</summary>
    public void LookAtThePower(CameraPowerStatus power) => Driver.TakeRound(Heat.BeginLook(), power);

    /// <summary>What asking the driver for a usual picture threw, or none when one came.</summary>
    public Task<Exception?> OutcomeOfAPhotoAsync() =>
        CameraBench.OutcomeOfAsync(Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None));

    /// <summary>What the driver says of the module now.</summary>
    public async Task<PartHealth> ModuleAsync()
    {
        var health = await Driver.CheckHealthAsync(CancellationToken.None);
        return health.Single(answer => answer.Part == DevicePart.CameraModule);
    }

    /// <summary>When something at this count was, by the time of day now.</summary>
    public DateTimeOffset TimeOf(long timestamp) => Clock.GetUtcNow() - Clock.GetElapsedTime(timestamp);

    /// <summary>The count this much after another.</summary>
    public long After(long timestamp, TimeSpan time) =>
        timestamp + time.Ticks * Clock.TimestampFrequency / TimeSpan.TicksPerSecond;

    /// <summary>The still a call gave, failing when it doesn't come in real time or the call failed.</summary>
    public static async Task<CameraStill> StillOfAsync(Task<CameraStill> call)
    {
        Assert.That(await CameraBench.OutcomeOfAsync(call), Is.Null, "no still came");
        return await call;
    }

    /// <summary>Why a call failed as a capture, or none when it ended in any other way.</summary>
    public static async Task<CameraCause?> CauseOfAsync(Task call) =>
        (await CameraBench.OutcomeOfAsync(call) as CaptureFailedException)?.Cause;

    /// <summary>Waits for something the test has already decided, failing with these words if it never comes.</summary>
    public static async Task AssertComesAsync(Task coming, string otherwise) =>
        Assert.That(await Task.WhenAny(coming, Task.Delay(Patience)), Is.SameAs(coming), otherwise);

    /// <summary>Waits until this holds, failing with these words if it doesn't in real time.</summary>
    public static async Task AssertBecomesAsync(Func<bool> holds, string otherwise) =>
        Assert.That(await Task.Run(() => SpinWait.SpinUntil(holds, Patience)), Is.True, otherwise);
}
