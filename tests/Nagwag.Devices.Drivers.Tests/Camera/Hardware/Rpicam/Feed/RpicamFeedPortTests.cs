using System.ComponentModel;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Arguments;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Running;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Feed;

/// <summary>
/// An opening starts one program and comes back with its first picture, or ends that program before anyone hears that
/// it failed. No program outlives the port.
/// </summary>
public sealed class RpicamFeedPortTests
{
    /// <summary>The words of the camera's program when the board has no room for its pictures.</summary>
    private const string NoMemory = "ERROR: *** failed to allocate capture buffers for stream ***";

    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    private OpenedProgram _camera = null!;

    /// <summary>A port that has started nothing yet.</summary>
    [SetUp]
    public void MakeThePort() => _camera = new OpenedProgram();

    /// <summary>Lets the port go.</summary>
    [TearDown]
    public void LetItGo() => _camera.Dispose();

    /// <summary>
    /// The program is started with the arguments its settings give, sends without end, and can be asked to end.
    /// </summary>
    [Test]
    public async Task AnOpening_StartsTheProgram_WithItsSettings()
    {
        var (_, program) = await _camera.OpenAsync();

        Assert.That(program.Arguments, Is.EqualTo(new[]
        {
            "--nopreview", "--timeout", "0", "--keypress", "--codec", "mjpeg", "--framerate", "2",
            "--mode", "2304:1296:10", "--width", "2304", "--height", "1296", "--quality", "93", "--rotation", "0",
            "--lens-position", "0.33", "--flush", "-o", "-", "--metadata", "-", "--metadata-format", "txt"
        }));
    }

    /// <summary>
    /// The lens is always held somewhere by name, the picture is turned the way the camera sits, and the pace is the
    /// setting's.
    /// </summary>
    [Test]
    public void OtherSettings_ReachTheProgram()
    {
        var still = new StillSettings { LensDioptres = null, Mounting = CameraMounting.UpsideDown, Quality = 80 };
        var arguments = FeedArguments.For(new FeedSettings(still) { PicturesPerSecond = 5 });

        Assert.Multiple(() =>
        {
            Assert.That(ValueOf("--lens-position"), Is.EqualTo("default"));
            Assert.That(ValueOf("--rotation"), Is.EqualTo("180"));
            Assert.That(ValueOf("--quality"), Is.EqualTo("80"));
            Assert.That(ValueOf("--framerate"), Is.EqualTo("5"));
        });

        string ValueOf(string flag) => arguments[arguments.ToList().IndexOf(flag) + 1];
    }

    /// <summary>A setting the open camera can't take is refused by name, and one at its edge isn't.</summary>
    [TestCase(1, 2304, 1296, "PicturesPerSecond")]
    [TestCase(11, 2304, 1296, "PicturesPerSecond")]
    [TestCase(2, 2306, 1296, "Width")]
    [TestCase(2, 2304, 1298, "Height")]
    [TestCase(2, 2303, 1296, "Width")]
    [TestCase(2, 2304, 1296, null)]
    [TestCase(10, 2304, 1296, null)]
    public void ASettingItCantTake_IsRefused_ByName(int pace, int width, int height, string? named)
    {
        var settings = new FeedSettings(new StillSettings { Width = width, Height = height })
        {
            PicturesPerSecond = pace
        };

        Assert.That(() => new OpenedProgram(settings).Dispose(), named is null
            ? Throws.Nothing
            : Throws.TypeOf<ArgumentOutOfRangeException>().With.Property(nameof(ArgumentException.ParamName))
                .EqualTo(named));
    }

    /// <summary>
    /// At the slowest pace two pictures in a row may be late, and the camera is still not taken for a quiet one.
    /// </summary>
    [Test]
    public void TheSlowestPace_LeavesRoomForLatePictures() =>
        Assert.That(TimeSpan.FromSeconds(3.0 / FeedSettings.SlowestPace),
            Is.LessThan(FeedLimits.Provisional.LongestQuiet));

    /// <summary>A program that can't be started fails the opening with why, and the next one may work.</summary>
    [Test]
    public async Task AProgramThatCantStart_FailsTheOpening()
    {
        _camera.StartFailure = new Win32Exception(2);

        var failure = await FakeStillChild.OutcomeOfAsync(_camera.Port.OpenAsync(CancellationToken.None));

        Assert.That(failure, Is.TypeOf<CaptureFailedException>()
            .With.Property(nameof(CaptureFailedException.Cause)).EqualTo(CameraCause.StartFailed)
            .And.InnerException.SameAs(_camera.StartFailure));
        _camera.StartFailure = null;
        Assert.That(async () => await _camera.OpenAsync(), Throws.Nothing);
    }

    /// <summary>
    /// An opening called off before its first picture asks its program to end, and only says so once it is gone.
    /// </summary>
    [Test]
    public async Task AnOpeningThatIsCalledOff_LeavesNoProgram()
    {
        using var leaving = new CancellationTokenSource();
        var opening = _camera.Port.OpenAsync(leaving.Token);
        var program = await _camera.StartedAsync(1);

        await leaving.CancelAsync();
        await OpenedProgram.AskedAsync(program);
        await Task.Delay(TimeSpan.FromMilliseconds(100));
        bool saidTooSoon = opening.IsCompleted;
        program.Exit(0, []);

        Assert.That(await FakeStillChild.OutcomeOfAsync(opening), Is.InstanceOf<OperationCanceledException>());
        Assert.That(saidTooSoon, Is.False, "it said so while the program still ran");
        Assert.That(_camera.Port.HoldsAChild, Is.False);
    }

    /// <summary>
    /// The first picture fails and says 60, and its program won't go. The opening tells of the program, and still of
    /// the camera's warmth.
    /// </summary>
    [Test]
    public async Task AnOpeningWhoseProgramWontGo_StillSaysHowWarmTheCameraWas()
    {
        var opening = _camera.Port.OpenAsync(CancellationToken.None);
        var program = await _camera.StartedAsync(1);
        program.ShrugsOffKill = true;

        program.WriteOutput([.. WrittenByTheCamera.Jpeg(), .. "SensorTemperature=60.000000\n\n"u8]);
        await OpenedProgram.AskedAsync(program);
        _camera.Clock.Advance(RpicamLimits.Provisional.AskBound);
        await program.Killed.WaitAsync(TimeSpan.FromSeconds(5));
        _camera.Clock.Advance(RpicamLimits.Provisional.ReapBound);

        Assert.That(await FakeStillChild.OutcomeOfAsync(opening), Is.TypeOf<CaptureFailedException>()
            .With.Property(nameof(CaptureFailedException.Cause)).EqualTo(CameraCause.Unreapable)
            .And.Property(nameof(CaptureFailedException.SensorCelsius)).EqualTo(60));
        program.Exit(FakeStillChild.KilledExit, []);
    }

    /// <summary>One that is called off before it began starts nothing.</summary>
    [Test]
    public void AnOpeningCalledOffBefore_StartsNothing()
    {
        Assert.That(async () => await _camera.Port.OpenAsync(new CancellationToken(canceled: true)),
            Throws.InstanceOf<OperationCanceledException>());
        Assert.That(_camera.Starts, Is.Zero);
    }

    /// <summary>
    /// A board with no room for the pictures is tried once more a second later, never sooner, and a second time without
    /// room is the end of it.
    /// </summary>
    [Test]
    public async Task ABoardWithNoRoom_IsTriedOnceMore()
    {
        var opening = _camera.Port.OpenAsync(CancellationToken.None);
        (await _camera.StartedAsync(1)).Exit(255, [], NoMemory);
        await Task.Delay(TimeSpan.FromMilliseconds(100));
        _camera.Clock.Advance(TimeSpan.FromSeconds(1) - Tick);
        await Task.Delay(TimeSpan.FromMilliseconds(100));
        int before = _camera.Starts;

        _camera.Clock.Advance(Tick);
        (await _camera.StartedAsync(2)).Exit(255, [], NoMemory);

        Assert.That(before, Is.EqualTo(1), "it was tried again too soon");
        Assert.That(await OpenedProgram.CauseOfAsync(opening), Is.EqualTo(CameraCause.NoCameraMemory));
        Assert.That(_camera.Starts, Is.EqualTo(2));
    }

    /// <summary>
    /// The second try is made only while the opening still has three seconds after the pause, and any other failure is
    /// never tried again.
    /// </summary>
    [TestCase(3, NoMemory, 2)]
    [TestCase(3.1, NoMemory, 1)]
    [TestCase(0, "ERROR: *** something else ***", 1)]
    public async Task TheSecondTry_NeedsItsTime_AndItsReason(double secondsGone, string said, int starts)
    {
        var opening = _camera.Port.OpenAsync(CancellationToken.None);
        var program = await _camera.StartedAsync(1);
        _camera.Clock.Advance(TimeSpan.FromSeconds(secondsGone));
        program.Exit(255, [], said);
        await Task.Delay(TimeSpan.FromMilliseconds(100));
        _camera.Clock.Advance(TimeSpan.FromSeconds(1));
        if (starts == 2) (await _camera.StartedAsync(2)).Exit(255, [], said);

        Assert.That(await OpenedProgram.CauseOfAsync(opening), Is.Not.Null);
        Assert.That(_camera.Starts, Is.EqualTo(starts));
    }

    /// <summary>
    /// The port and the single stills share one look for other camera programs, so it is waited out once for both.
    /// </summary>
    [Test]
    public async Task AnotherProgram_IsWaitedForOnce_AndThenNamedAtOnce()
    {
        _camera.InTheWay = new RunningProgram(7, "rpicam-hello") { MemoryBytes = 1 };
        var first = _camera.Port.EnsureVacantAsync(CancellationToken.None);
        await Task.Delay(TimeSpan.FromMilliseconds(100));
        Assert.That(first.IsCompleted, Is.False, "it never waited for the other program");
        for (int looks = 0; looks < 20; looks++)
        {
            _camera.Clock.Advance(TimeSpan.FromMilliseconds(250));
            await Task.Delay(5);
        }

        Assert.That(await OpenedProgram.CauseOfAsync(first), Is.EqualTo(CameraCause.HeldElsewhere));
        Assert.That(await OpenedProgram.CauseOfAsync(_camera.Port.EnsureVacantAsync(CancellationToken.None)),
            Is.EqualTo(CameraCause.HeldElsewhere));
    }

    /// <summary>
    /// The camera on the board is kept open by the video program at its one fixed place, and it is started so that it
    /// can be asked to end. A program that can't be asked would be killed at every closing.
    /// </summary>
    [Test]
    public void TheBoardsProgram_IsTheVideoOne_AndCanBeAsked()
    {
        var program = RpicamFeedPort.BoardsProgram;

        Assert.That((program.Path, program.CanBeAsked), Is.EqualTo(("/usr/bin/rpicam-vid", true)));
    }

    /// <summary>
    /// A port that is let go while its camera is open kills the program, so none outlives the service, and starts no
    /// other. One whose feed was closed in order has nothing left to kill.
    /// </summary>
    [Test]
    public async Task APortLetGo_LeavesNoProgram([Values] bool closedBefore)
    {
        var (feed, program) = await _camera.OpenAsync();
        if (closedBefore)
        {
            var closing = feed.DisposeAsync().AsTask();
            await OpenedProgram.AskedAsync(program);
            program.Exit(0, []);
            await FakeStillChild.OutcomeOfAsync(closing);
        }

        _camera.Port.Dispose();

        Assert.That(program.Kills, Is.EqualTo(closedBefore ? 0 : 1));
        Assert.That(async () => await _camera.Port.OpenAsync(CancellationToken.None),
            Throws.InstanceOf<ObjectDisposedException>());
    }
}
