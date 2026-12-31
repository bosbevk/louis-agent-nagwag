using LouisAgent.Choices;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Contract.Stopping;
using Nagwag.Devices.Contract.Testing.Camera.Rigs;
using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Board.Heat.Hardware;
using Nagwag.Devices.Drivers.Board.Heat.Hardware.Sysfs;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware.Power;
using Nagwag.Devices.Drivers.Camera.Heat.Watch;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Drivers.IntegrationTests.Bench;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Bounds;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Hosting.Qualification;
using Nagwag.Devices.Service.Hosting.Stopping;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.Settings.Stills;

namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench;

/// <summary>
/// The Eye's own camera on the bench, behind the driver that takes its stills, with the numbers and the deadlines the
/// device service gives it. Its pictures go to the check that asked for them and nowhere else.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public class BenchCameraRig : IBenchRig, ICameraRig
{
    private readonly RpicamCameraHardware _hardware;
    private readonly DriverRoles _driver;
    private readonly BenchBound _bound;

    /// <summary>The real driver over the board's own camera. No still is taken yet.</summary>
    public BenchCameraRig()
        : this((stills, limits, time) => new RpicamCameraHardware(stills, limits, time), WireUp, TimeProvider.System)
    {
    }

    /// <summary>The driver the second makes over the hardware the first makes, which is the rig's to let go.</summary>
    private protected BenchCameraRig(
        Func<StillSettings, RpicamLimits, TimeProvider, RpicamCameraHardware> makeHardware,
        Func<ICameraHardware, TimeProvider, DriverRoles> makeDriver, TimeProvider time)
    {
        Clock = time;
        _bound = new BenchBound(time);
        _hardware = makeHardware(new CameraStillOptions().ToSettings(), RpicamLimits.Provisional, time);

        try
        {
            _driver = makeDriver(_hardware, time);
        }
        catch
        {
            // Nobody gets a rig that failed here, so nobody else can let its hardware go.
            _hardware.Dispose();
            throw;
        }

        Camera = new BoundedCamera(_driver.Camera, _bound, CaptureDeadline, AimDeadline, CheckDeadline);
    }

    /// <inheritdoc cref="IBenchRig.Part" />
    public static BenchPart Part => BenchPart.Camera;

    /// <inheritdoc cref="IBenchRig.QualifyDeadline" />
    public static TimeSpan QualifyDeadline => new QualificationOptions().Deadline;

    /// <summary>
    /// How long a whole check may take. The contract's longest check asks for a picture twice, so it gets both of those
    /// waits and some room.
    /// </summary>
    public static TimeSpan WholeCheckDeadline => 2 * CaptureDeadline + IBenchRig.Room;

    /// <inheritdoc cref="IBenchRig.StopDeadline" />
    public static TimeSpan StopDeadline => new OrderlyStopOptions().Deadline;

    /// <summary>How long a picture or a look at the scene's light may take.</summary>
    public static TimeSpan CaptureDeadline => new CameraOptions().CaptureDeadline;

    /// <summary>How long an aim may take, or a question about where the head is.</summary>
    public static TimeSpan AimDeadline => new CameraOptions().AimDeadline;

    /// <summary>How long one look at the camera's health may take.</summary>
    public static TimeSpan CheckDeadline => new HealthOptions().CheckDeadline;

    /// <inheritdoc />
    public ICamera Camera { get; }

    /// <inheritdoc />
    public TimeProvider Clock { get; }

    /// <summary>The camera has no motors, so it answers for its module alone.</summary>
    public IReadOnlyList<DevicePart> Parts => ICamera.FixedParts;

    /// <summary>The driver judges no scene yet, so it can't tell, whatever stands in front of the camera.</summary>
    public SceneLight JudgedScene => SceneLight.Unknown;

    /// <inheritdoc />
    public bool HasCallsRunning => _bound.HasCallsRunning;

    /// <summary>Every media and video file under this folder, since the still's program may open any of them.</summary>
    public static IReadOnlyList<string> Nodes(string deviceRoot) =>
    [
        .. new[] { "media*", "video*" }
            .SelectMany(names => Directory.EnumerateFileSystemEntries(deviceRoot, names))
            .Order(StringComparer.Ordinal)
    ];

    /// <summary>Has the driver take one still and let it go.</summary>
    public Task QualifyAsync(CancellationToken cancellationToken) => _driver.Start.QualifyAsync(cancellationToken);

    /// <inheritdoc />
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        try
        {
            // Only the driver ends a still that is under way and says when its child couldn't be seen gone.
            await _driver.End.StopAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _hardware.Dispose();
        }
    }

    /// <summary>The same stop within its deadline, for whoever knows the rig only from the contract.</summary>
    public async ValueTask DisposeAsync()
    {
        await _bound.StopAsync(StopAsync, StopDeadline, $"the stop of {GetType().Name}").ConfigureAwait(false);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// The driver as the device service makes it, its heat watched by what the board itself says of the Pi's chip and
    /// the camera's power, but its notes go in the case's own output.
    /// </summary>
    internal static DriverRoles WireUp(ICameraHardware hardware, TimeProvider time) =>
        WireUp(hardware, time, new SysfsPiThermometer(), new SysfsCameraPower());

    /// <summary>The same driver, its heat watched by these two.</summary>
    internal static DriverRoles WireUp(
        ICameraHardware hardware, TimeProvider time, IPiThermometer thermometer, ICameraPower power)
    {
        var pi = new PiTemperatureReader(thermometer, time);

        // A camera that can stay open judges its own pictures, so the watch has to go by that same record.
        var heat = hardware.OwnHeat ?? new CameraHeat(HeatLimits.Highest, time);
        var watch = new HeatWatch(heat, pi, power, time);
        return DriverRoles.Of(new CameraDriver(hardware, watch, new OutputJournal(TestContext.Out, time), time));
    }

    /// <summary>One driver in each of the three roles a rig has for it. The rig stops it.</summary>
    internal sealed record DriverRoles(ICamera Camera, IQualifies Start, IStops End)
    {
        /// <summary>A driver that has all three roles.</summary>
        public static DriverRoles Of<TDriver>(TDriver driver) where TDriver : ICamera, IQualifies, IStops =>
            new(driver, driver, driver);
    }

    /// <summary>
    /// Puts what the driver notes in the case's own output, for whoever reads the run. That is what went wrong and what
    /// the still's program said about it, never a picture.
    /// </summary>
    private sealed class OutputJournal(TextWriter output, TimeProvider time) : ICameraJournal
    {
        /// <inheritdoc />
        public void Write(CameraNote note)
        {
            var now = time.GetUtcNow().UtcDateTime;
            var sensorTime = note.SensorTimeUtc?.UtcDateTime;
            string? cause = note.Failure?.Cause.Wire();
            string? said = note.Failure?.Detail ?? note.Failure?.InnerException?.Message;
            output.WriteLine($"{now:O} {note.Part.Wire()} {note.Finding.Wire()} {cause} {sensorTime:O} {said}");
        }
    }
}
