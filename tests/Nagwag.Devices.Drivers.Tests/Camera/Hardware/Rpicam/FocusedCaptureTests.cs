using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Drivers.Tests.Camera.Fakes;
using Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Output.Measured;
using Nagwag.Devices.Drivers.Tests.Camera.Notes;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam;

/// <summary>
/// A picture with settings of its own, on a camera that has given a still before: the longer time is for a search
/// alone, a distance past the lens's reach or a setting past its limit starts nothing, and however a picture with its
/// own focus ends the next one is usual again.
/// </summary>
public sealed class FocusedCaptureTests
{
    /// <summary>5 s warm and 7 s for a search, two times that differ, so a picture given the wrong one shows.</summary>
    private static readonly StillSettings Settings = new()
    {
        WarmTimeout = TimeSpan.FromSeconds(5),
        FocusTimeout = TimeSpan.FromSeconds(7)
    };

    /// <summary>A search for focus.</summary>
    private static readonly PictureFocus Search = new PictureFocus.Automatic(FocusRange.Full, FocusSpeed.Normal);

    /// <summary>The lens sent to 40 cm.</summary>
    private static readonly PictureFocus AtADistance = new PictureFocus.AtDistance(2.5);

    /// <summary>The smallest step of the fake clock.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    /// <summary>How long real time is given for a capture that must not have finished yet.</summary>
    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(100);

    private FakeTimeProvider _clock = null!;
    private List<FakeStillChild> _started = null!;
    private RpicamCameraHardware _camera = null!;

    /// <summary>A way for a picture with its own focus to end.</summary>
    public enum Ending
    {
        /// <summary>It gives its still.</summary>
        Came,

        /// <summary>Its program ends with an error.</summary>
        Failed,

        /// <summary>It runs out of its time.</summary>
        TimedOut,

        /// <summary>Its caller calls it off, and its program ends by itself.</summary>
        CalledOff,

        /// <summary>Its program can't be ended, and goes by itself later.</summary>
        GoneLater
    }

    /// <summary>A camera over fake children, on its own fake clock, that has given one usual still.</summary>
    [SetUp]
    public async Task MakeTheCamera()
    {
        _clock = new FakeTimeProvider();
        _started = [];
        _camera = CameraWith(Settings);
        await TakeAUsualStillAsync();
    }

    /// <summary>Lets the adapter go.</summary>
    [TearDown]
    public void DisposeTheCamera() => _camera.Dispose();

    /// <summary>
    /// Each kind of picture beside the time it has: the search's own, and the usual one for the others.
    /// </summary>
    private static IEnumerable<TestCaseData> TimesOfEachFocus() =>
    [
        new TestCaseData(Search, 7).SetArgDisplayNames(nameof(Search), "7 s"),
        new TestCaseData(AtADistance, 5).SetArgDisplayNames(nameof(AtADistance), "5 s"),
        new TestCaseData(new PictureFocus.Held(), 5).SetArgDisplayNames(nameof(PictureFocus.Held), "5 s")
    ];

    /// <summary>A picture that ends a tick before its time is taken.</summary>
    [TestCaseSource(nameof(TimesOfEachFocus))]
    public async Task APictureThatEndsATickBeforeItsTime_IsTaken(PictureFocus focus, int seconds)
    {
        var capture = CaptureAsync(focus);
        _clock.Advance(TimeSpan.FromSeconds(seconds) - Tick);
        await Task.Delay(Moment);
        _started[^1].Exit(0, FakeStillChild.Jpeg);

        Assert.That(await FakeStillChild.OutcomeOfAsync(capture), Is.Null);
    }

    /// <summary>A picture that hangs has its program ended at its time, as a timeout.</summary>
    [TestCaseSource(nameof(TimesOfEachFocus))]
    public async Task APictureThatHangs_IsEndedAtItsTime(PictureFocus focus, int seconds)
    {
        var capture = CaptureAsync(focus);
        _clock.Advance(TimeSpan.FromSeconds(seconds));

        Assert.That(await CauseOfAsync(capture), Is.EqualTo(CameraCause.TimedOut));
    }

    /// <summary>A search runs by the two times its settings give, not by the ones the camera would have had.</summary>
    [Test]
    public async Task ASearch_RunsByItsOwnTwoSettings()
    {
        using var camera = CameraWith(Settings with
        {
            FocusSettle = TimeSpan.FromSeconds(2),
            FocusTimeout = TimeSpan.FromSeconds(6)
        });

        var capture = camera.CaptureStillAsync(new PictureRequest { Focus = Search }, CancellationToken.None);
        string[] settle = ["-t", "2000"];
        Assert.That(_started[^1].Arguments.SkipWhile(argument => argument != "-t").Take(2), Is.EqualTo(settle));
        _clock.Advance(TimeSpan.FromSeconds(6) - Tick);
        await Task.Delay(Moment);
        Assert.That(_started[^1].Killed.IsCompleted, Is.False, "ended before its time");
        _clock.Advance(Tick);

        Assert.That(await CauseOfAsync(capture), Is.EqualTo(CameraCause.TimedOut));
    }

    /// <summary>
    /// A usual picture that looks for focus is ended at the ordinary time, here longer than a search's own.
    /// </summary>
    [Test]
    public async Task ASearchThatKeepsTheUsualTime_IsEndedAtTheOrdinaryLimit()
    {
        using var camera = CameraWith(Settings with
        {
            WarmTimeout = TimeSpan.FromSeconds(8),
            ColdTimeout = TimeSpan.FromSeconds(8),
            FocusTimeout = TimeSpan.FromSeconds(7)
        });
        var usual = new PictureFocus.Automatic(FocusRange.Full, FocusSpeed.Normal) { KeepsTheUsualTime = true };

        var capture = camera.CaptureStillAsync(new PictureRequest { Focus = usual }, CancellationToken.None);
        _clock.Advance(TimeSpan.FromSeconds(8) - Tick);
        await Task.Delay(Moment);
        Assert.That(_started[^1].Killed.IsCompleted, Is.False, "ended before its time");
        _clock.Advance(Tick);

        Assert.That(await CauseOfAsync(capture), Is.EqualTo(CameraCause.TimedOut));
    }

    /// <summary>
    /// A distance the lens can't be sent to is refused by the adapter itself, with nothing started, and the next
    /// picture comes. The utility would have taken it without a word.
    /// </summary>
    [TestCase(10.1)]
    [TestCase(-0.1)]
    [TestCase(double.NaN)]
    public async Task ADistancePastTheReach_IsRefused_StartingNothing(double lensDioptres)
    {
        int before = _started.Count;

        var refused = CaptureAsync(new PictureFocus.AtDistance(lensDioptres));
        Assert.That(_started, Has.Count.EqualTo(before));
        Assert.That(await FakeStillChild.OutcomeOfAsync(refused), Is.TypeOf<ArgumentOutOfRangeException>()
            .With.Property(nameof(ArgumentException.ParamName)).EqualTo("request"));

        await TakeAUsualStillAsync();
    }

    /// <summary>A part, a light and a finish just past what may be asked for.</summary>
    private static IEnumerable<TestCaseData> PicturesPastTheLimits() =>
    [
        new TestCaseData(new PictureRequest
            {
                Framing = new PictureFraming { Area = new ViewArea(0, 0, 0.079, 0.5) }
            })
            .SetArgDisplayNames(nameof(PictureRequest.Framing)),
        new TestCaseData(new PictureRequest { Light = new PictureLight { Ev = 3.1 } })
            .SetArgDisplayNames(nameof(PictureRequest.Light)),
        new TestCaseData(new PictureRequest { Finish = new PictureFinish { Sharpness = 4.1 } })
            .SetArgDisplayNames(nameof(PictureRequest.Finish))
    ];

    /// <summary>
    /// A framing, a light or a finish past its limit is refused by the adapter itself with nothing started, never moved
    /// inside. The camera's heat hears of no program then, and does hear of the next picture's.
    /// </summary>
    [TestCaseSource(nameof(PicturesPastTheLimits))]
    public async Task APicturePastItsLimits_IsRefused_StartingNothing_AndTheHeatHearsNothing(PictureRequest request)
    {
        int before = _started.Count;
        var heat = QuietWatch.BuildBesideACoolPi(_clock).Heat;
        var stills = new MeasuredStills(_camera, heat);
        var look = heat.BeginLook();

        var refused = stills.CaptureStillAsync(request, CancellationToken.None);
        Assert.That(_started, Has.Count.EqualTo(before));
        Assert.That(await FakeStillChild.OutcomeOfAsync(refused), Is.TypeOf<ArgumentOutOfRangeException>()
            .With.Property(nameof(ArgumentException.ParamName)).EqualTo("request"));
        Assert.That(heat.HasBeenIdleSince(look), Is.True, "the heat heard of a program");

        var next = stills.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        _started[^1].Exit(0, FakeStillChild.CoolStill);
        Assert.That(await FakeStillChild.OutcomeOfAsync(next), Is.Null);
        Assert.That(heat.HasBeenIdleSince(look), Is.False, "the heat never heard of the next picture");
    }

    /// <summary>
    /// A close-up is taken with today's command for one, and the next ordinary picture has the first one's exactly.
    /// </summary>
    [Test]
    public async Task ACloseUp_IsTaken_AndNothingOfItStaysForTheNext()
    {
        var request = new PictureRequest
        {
            Framing = new PictureFraming { Area = new ViewArea(0.4, 0.4, 0.12, 0.12), Width = 1536 },
            Light = new PictureLight { Ev = -0.7 },
            Finish = new PictureFinish { Sharpness = 1.5 }
        };

        var closeUp = _camera.CaptureStillAsync(request, CancellationToken.None);
        Assert.That(await Task.WhenAny(closeUp, Task.Delay(Moment)), Is.Not.SameAs(closeUp), "it was refused");
        _started[^1].Exit(0, FakeStillChild.Jpeg);
        Assert.That(await FakeStillChild.OutcomeOfAsync(closeUp), Is.Null);
        await TakeAUsualStillAsync();

        Assert.That(_started, Has.Count.EqualTo(3));
        Assert.That(_started[^1].Arguments, Is.EqualTo(_started[0].Arguments));
    }

    /// <summary>Beside the refusals: both ends of the reach are taken.</summary>
    [TestCase(0)]
    [TestCase(10)]
    public async Task ADistanceAtEitherEndOfTheReach_IsTaken(double lensDioptres)
    {
        var capture = CaptureAsync(new PictureFocus.AtDistance(lensDioptres));
        _started[^1].Exit(0, FakeStillChild.Jpeg);

        Assert.That(await FakeStillChild.OutcomeOfAsync(capture), Is.Null);
    }

    /// <summary>
    /// A picture comes back with what the camera says of its lens, read beside the focus that picture was asked for
    /// with: the same words after a search and after a held lens mean different things.
    /// </summary>
    [Test]
    public async Task WhatTheCameraSaysOfItsLens_IsReadBesideWhatWasAsked()
    {
        var found = await ReadingAfterAsync(Search, MeasuredMetadata.Found);
        var usual = await ReadingAfterAsync(new PictureFocus.Held(), MeasuredMetadata.Ordinary);
        var neverSearched = await ReadingAfterAsync(Search, MeasuredMetadata.Ordinary);

        Assert.Multiple(() =>
        {
            Assert.That(LensOf(found), Is.EqualTo((2.663995, FocusResult.Found, 9672)));
            Assert.That(LensOf(usual), Is.EqualTo((1, FocusResult.Held, 5443)));
            Assert.That(LensOf(neverSearched), Is.EqualTo((1, FocusResult.NotSaid, 5443)));
        });
    }

    /// <summary>What a reading says of the lens.</summary>
    private static (double? Dioptres, FocusResult Focus, int? Score) LensOf(PictureReading reading) =>
        (reading.LensDioptres, reading.Focus, reading.FocusScore);

    /// <summary>What a picture with this focus says of its lens, when its program prints this text after it.</summary>
    private async Task<PictureReading> ReadingAfterAsync(PictureFocus focus, byte[] metadata)
    {
        var capture = CaptureAsync(focus);
        _started[^1].Exit(0, [.. FakeStillChild.Jpeg, .. metadata]);
        Assert.That(await FakeStillChild.OutcomeOfAsync(capture), Is.Null);
        return (await capture).Reading;
    }

    /// <summary>
    /// However a picture with its own focus ended, the next usual one is asked for exactly as the first one was.
    /// </summary>
    [Test]
    public async Task AfterAPictureWithItsOwnFocus_TheNextUsualOne_IsAskedForAsAlways([Values] Ending ending,
        [Values] bool searches)
    {
        var usual = _started[0].Arguments;
        await EndAPictureAsync(searches ? Search : AtADistance, ending);
        Assert.That(_started, Has.Count.EqualTo(2));

        await TakeAUsualStillAsync();

        Assert.That(_started[^1].Arguments, Is.EqualTo(usual));
    }

    /// <summary>
    /// The module is proved by one still, asked for exactly as a usual one is, and its time isn't called proven, since
    /// it was read off the clock and not worked out from the sensor's count.
    /// </summary>
    [Test]
    public async Task AProof_IsOneUsualStill_WhoseTimeIsStillToBeChecked()
    {
        var proof = _camera.ProveAsync(CancellationToken.None);
        Assert.That(_started, Has.Count.EqualTo(2), "the still that was there already, and the proof's own");
        _started[^1].Exit(0, FakeStillChild.WithMetadata(FakeStillChild.WallClockLine));

        Assert.That(await FakeStillChild.OutcomeOfAsync(proof), Is.Null);
        Assert.Multiple(() =>
        {
            Assert.That(_started[^1].Arguments, Is.EqualTo(_started[0].Arguments));
            Assert.That(proof.Result.SensorTimeUtc, Is.EqualTo(FakeStillChild.WallClock));
            Assert.That(proof.Result.IsTimeProven, Is.False);
        });
    }

    /// <summary>
    /// The driver over this adapter takes a picture with its own focus, and its module stays well, no failure noted.
    /// </summary>
    [Test]
    public async Task ThroughTheDriver_APictureWithItsOwnFocus_IsTaken_AndTheModuleStaysWell(
        [Values] bool searches)
    {
        var journal = new RecordingCameraJournal();
        var watch = QuietWatch.BuildBesideACoolPi(_clock);
        var driver = new CameraDriver(_camera, watch, journal, _clock);
        journal.Follow(driver);
        var qualification = driver.QualifyAsync(CancellationToken.None);
        _started[^1].Exit(0, FakeStillChild.CoolStill);
        Assert.That(await FakeStillChild.OutcomeOfAsync(qualification), Is.Null);

        var request = new PictureRequest { Focus = searches ? Search : AtADistance };
        var capture = driver.CaptureAsync(request, CancellationToken.None);
        _started[^1].Exit(0, FakeStillChild.CoolStill);
        var outcome = await FakeStillChild.OutcomeOfAsync(capture);
        var health = await driver.CheckHealthAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(outcome, Is.Null);
            Assert.That(_started, Has.Count.EqualTo(3), "the first still, the driver's own check and this one");
            Assert.That(health, Does.Contain(PartHealth.Ok(DevicePart.CameraModule)));
            Assert.That(journal.Notes.Select(note => note.Finding), Has.None.EqualTo(CameraFinding.StillFailed));
        });
    }

    /// <summary>Asks for a picture with this focus and sees it end this way, its program gone.</summary>
    private async Task EndAPictureAsync(PictureFocus focus, Ending ending)
    {
        using var callOff = new CancellationTokenSource();
        var capture = _camera.CaptureStillAsync(new PictureRequest { Focus = focus }, callOff.Token);
        var child = _started[^1];
        switch (ending)
        {
            case Ending.Came:
                child.Exit(0, FakeStillChild.Jpeg);
                Assert.That(await FakeStillChild.OutcomeOfAsync(capture), Is.Null);
                break;
            case Ending.Failed:
                child.Exit(255, []);
                Assert.That(await CauseOfAsync(capture), Is.EqualTo(CameraCause.ExitFailed));
                break;
            case Ending.TimedOut:
                _clock.Advance(Settings.FocusTimeout);
                Assert.That(await CauseOfAsync(capture), Is.EqualTo(CameraCause.TimedOut));
                break;
            case Ending.CalledOff:
                await callOff.CancelAsync();
                child.Exit(0, FakeStillChild.Jpeg);
                Assert.That(await FakeStillChild.OutcomeOfAsync(capture), Is.Null);
                break;
            case Ending.GoneLater:
                child.ShrugsOffKill = true;
                await callOff.CancelAsync();

                // The longer of the two times, so either kind of picture has run out of its own.
                _clock.Advance(Settings.FocusTimeout);
                await FakeStillChild.OutcomeOfAsync(child.Killed);
                _clock.Advance(RpicamLimits.Provisional.ReapBound);
                Assert.That(await CauseOfAsync(capture), Is.EqualTo(CameraCause.Unreapable));
                child.Exit(FakeStillChild.KilledExit, []);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(ending), ending, null);
        }
    }

    /// <summary>Why this capture failed, or none when it didn't fail as one.</summary>
    private static async Task<CameraCause?> CauseOfAsync(Task capture) =>
        (await FakeStillChild.OutcomeOfAsync(capture) as CaptureFailedException)?.Cause;

    /// <summary>Asks for a picture with this focus.</summary>
    private Task<CameraStill> CaptureAsync(PictureFocus focus) =>
        _camera.CaptureStillAsync(new PictureRequest { Focus = focus }, CancellationToken.None);

    /// <summary>Takes one whole usual still.</summary>
    private async Task TakeAUsualStillAsync()
    {
        var still = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        _started[^1].Exit(0, FakeStillChild.Jpeg);
        Assert.That(await FakeStillChild.OutcomeOfAsync(still), Is.Null);
    }

    /// <summary>A camera with these settings, on the test's clock, its children kept in the test's list.</summary>
    private RpicamCameraHardware CameraWith(StillSettings settings) =>
        new(settings, RpicamLimits.Provisional, _clock, FakeStillChild.StartingInto(_started), () => null);
}
