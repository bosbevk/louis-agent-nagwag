using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Testing.Camera.Rigs;
using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Watch;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Emulators.Board;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Camera.Heat;

namespace Nagwag.Devices.Emulators.Tests.Camera.Rigs;

/// <summary>
/// The real camera driver over the pretend camera hardware, qualified as the device service qualifies it, on a clock
/// that never moves. It judges no scene, so a scene read must answer that it can't tell, and its module fails as a
/// port that stopped answering.
/// </summary>
public sealed class CameraDriverRig : ICameraFaultRig, ICameraFramingRig
{
    /// <summary>When every picture is taken, on the rig's clock.</summary>
    private static readonly DateTimeOffset Taken = new(2026, 12, 22, 21, 0, 0, TimeSpan.Zero);

    private readonly PretendCameraHardware _hardware = new();
    private readonly CameraDriver _driver;

    /// <summary>A driver that has qualified with its one still.</summary>
    public CameraDriverRig()
    {
        Clock = new FixedClock(Taken);
        var pi = new PiTemperatureReader(new PretendPiThermometer(), Clock);
        var watch = new HeatWatch(new CameraHeat(HeatLimits.Highest, Clock), pi, new PretendCameraPower(), Clock);
        _driver = new CameraDriver(_hardware, watch, new UnreadJournal(), Clock);

        // It waits for the watch's first round, which goes round on another thread and is over in a moment, since
        // everything pretend answers at once.
        _driver.QualifyAsync(CancellationToken.None).GetAwaiter().GetResult();
    }

    /// <inheritdoc />
    public ICamera Camera => _driver;

    /// <inheritdoc />
    public TimeProvider Clock { get; }

    /// <summary>The driver has no motors, so it answers for its module alone.</summary>
    public IReadOnlyList<DevicePart> Parts => ICamera.FixedParts;

    /// <summary>No scene is judged for this camera yet, so it can't tell.</summary>
    public SceneLight JudgedScene => SceneLight.Unknown;

    /// <summary>The module's port stops answering in time.</summary>
    public void FailModule() => _hardware.Fail(CameraCause.TimedOut);

    /// <summary>What the port heard, the qualification's still first.</summary>
    public IReadOnlyList<PictureRequest> Asked => _hardware.Requests;

    /// <inheritdoc />
    public void EndSearches(FocusResult result, double? lensDioptres) =>
        _hardware.Lens.EndSearches(result, lensDioptres);

    /// <inheritdoc />
    public void SetFocusScore(int? score) => _hardware.Lens.SetFocusScore(score);

    /// <inheritdoc />
    public void SetLight(LightReading light) => _hardware.Sensor.SetLight(light);

    /// <inheritdoc />
    public void SayNothingOfFraming() => _hardware.Sensor.SayNothingOfFraming();

    /// <summary>Stops the driver, so no still is left running.</summary>
    public ValueTask DisposeAsync() => new(_driver.StopAsync(CancellationToken.None));

    /// <summary>A journal nobody reads: the contract asks nothing of what the driver notes.</summary>
    private sealed class UnreadJournal : ICameraJournal
    {
        /// <summary>Lets the note go.</summary>
        public void Write(CameraNote note)
        {
        }
    }
}
