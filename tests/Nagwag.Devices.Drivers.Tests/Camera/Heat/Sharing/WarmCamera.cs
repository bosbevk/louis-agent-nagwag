using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Tests.Camera.Fakes;
using Nagwag.Devices.Drivers.Tests.Camera.Feed;
using Nagwag.Devices.Drivers.Tests.Camera.Notes;
using Nagwag.Devices.Drivers.Tests.Clocks;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Drivers.Tests.Camera.Heat.Sharing;

/// <summary>
/// A camera that has rested for 5 minutes beside a cool Pi, once as a driver over single stills, after a 48 that made
/// it too warm, and once as a camera that can open, which a warm one can't. Whatever it is asked next says 44.
/// </summary>
internal sealed class WarmCamera
{
    /// <summary>How long it has rested.</summary>
    private static readonly TimeSpan Rested = TimeSpan.FromMinutes(5);

    /// <summary>How far apart the looks at its power are, and the readings of the Pi.</summary>
    private static readonly TimeSpan Round = TimeSpan.FromSeconds(10);

    private readonly SteppedClock _clock = new();
    private readonly PretendCameraHardware _hardware = new();
    private readonly PretendCameraFeedPort _port;
    private readonly List<TimeSpan?> _seen = [];
    private readonly CameraDriver _driver;
    private readonly FedCameraHardware _fed;

    /// <summary>A camera nobody has used yet, beside a Pi that was read already.</summary>
    public WarmCamera()
    {
        Heat = new CameraHeat(HeatLimits.Highest, _clock);
        ReadTheCoolPi();
        _hardware.SetSensorCelsius(44);
        _port = new PretendCameraFeedPort(_clock);
        var stills = new RestSeeingStills(_hardware, Heat, _seen);
        var port = new RestSeeingFeedPort(_port, Heat, _seen);
        _driver = new CameraDriver(stills, QuietWatch.BuildOver(Heat), new RecordingCameraJournal(), _clock);
        _fed = new FedCameraHardware(port, stills, Heat, FeedLimits.Provisional, _clock);
    }

    /// <summary>What everybody told of its heat.</summary>
    public CameraHeat Heat { get; }

    /// <summary>How long it had rested, or that it didn't, each time its hardware was called since that rest.</summary>
    public IReadOnlyList<TimeSpan?> RestAsCalled => _seen;

    /// <summary>Gets too warm and rests, and then takes the still that proves the driver at its start.</summary>
    public async Task ProveAtTheStartAsync()
    {
        GetWarmAndRest();
        await AssertDoneAsync(_driver.QualifyAsync(CancellationToken.None));
    }

    /// <summary>Gets too warm and rests with a failure held, and then takes the trial that is due.</summary>
    public async Task TakeTrialAsync()
    {
        await AssertDoneAsync(_driver.QualifyAsync(CancellationToken.None));
        _hardware.Fail(CameraCause.ExitFailed);
        var failed = _driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
        Assert.That(await CameraBench.OutcomeOfAsync(failed), Is.Not.Null);
        _hardware.Mend();

        GetWarmAndRest();
        await AssertDoneAsync(_driver.TakeTrialAsync(CancellationToken.None));
    }

    /// <summary>Gets too warm and rests, and then takes a photo for a caller of the driver.</summary>
    public async Task TakePhotoAsync()
    {
        await AssertDoneAsync(_driver.QualifyAsync(CancellationToken.None));
        GetWarmAndRest();
        await AssertDoneAsync(_driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None));
    }

    /// <summary>The same photo, of the camera that can open and hasn't been.</summary>
    public async Task TakePhotoUnopenedAsync()
    {
        GetWarmAndRest();
        await AssertDoneAsync(_fed.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None));
    }

    /// <summary>Rests, never too warm, and then proves the camera that can open, which opens and closes it.</summary>
    public async Task ProveByOpeningAsync()
    {
        SayAndRest(celsius: 44, HeatStage.Normal);
        await SendPictureAsync(_fed.ProveAsync(CancellationToken.None));
    }

    /// <summary>Rests, never too warm, and then opens the camera to stay open, and closes it again.</summary>
    public async Task OpenAsync()
    {
        SayAndRest(celsius: 44, HeatStage.Normal);
        await SendPictureAsync(_fed.OpenAsync(CancellationToken.None));
        await AssertDoneAsync(_fed.StopAsync());
    }

    /// <summary>Has one photo say 48, which is too warm, and rests.</summary>
    private void GetWarmAndRest() => SayAndRest(celsius: 48, HeatStage.Warm);

    /// <summary>
    /// Has one photo say this, and lets 5 minutes go by, with a reading of the Pi and a look at the camera's power
    /// every 10 seconds.
    /// </summary>
    private void SayAndRest(double celsius, HeatStage stage)
    {
        Heat.BeginProgram();
        Heat.JudgeCamera(celsius);
        Heat.EndProgram();
        LookAtItsPower();
        for (var passed = Round; passed <= Rested; passed += Round)
        {
            _clock.Advance(Round);
            ReadTheCoolPi();
            LookAtItsPower();
        }

        Assert.That((Heat.JudgeNow(), Heat.RestNow()), Is.EqualTo(((HeatStage?)stage, (TimeSpan?)Rested)));
        _seen.Clear();
    }

    /// <summary>Goes through one round of the heat watch, which finds the Pi's chip cool.</summary>
    private void ReadTheCoolPi()
    {
        Heat.JudgePi(new PiTemperature(40, _clock.GetTimestamp()));
        Heat.HearOfARoundsEnd();
    }

    /// <summary>Looks at its power once, and finds it off.</summary>
    private void LookAtItsPower() =>
        Heat.TakeLook(Heat.BeginLook(), CameraPowerStatus.Off, _hardware.HoldsAChild);

    /// <summary>Has the camera that is being opened for this send one picture that says 44.</summary>
    private async Task SendPictureAsync(Task waiting)
    {
        var opened = _port.OpenedAsync(1);
        await FeedBench.AssertComesAsync(opened, "the camera was never opened");
        (await opened).SetSensorCelsius(44);
        _clock.Advance(FeedBench.Pace);
        await AssertDoneAsync(waiting);
    }

    /// <summary>Sees this end well.</summary>
    private static async Task AssertDoneAsync(Task call) =>
        Assert.That(await CameraBench.OutcomeOfAsync(call), Is.Null);
}
