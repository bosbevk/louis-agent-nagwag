using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Board.Heat.Hardware;
using Nagwag.Devices.Drivers.Board.Heat.Hardware.Sysfs;
using Nagwag.Devices.Drivers.Camera.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Feed;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware.Power;
using Nagwag.Devices.Drivers.IntegrationTests.Bench;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Bounds;
using Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench.Open.Holding;
using Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench.Open.Watching;
using Nagwag.Devices.Service.Hosting.Stopping;
using Nagwag.Devices.Service.Settings.Feed;
using Nagwag.Devices.Service.Settings.Stills;

namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench.Open;

/// <summary>
/// The Eye's own camera kept open on the bench, behind its driver and the watch over its heat, with the numbers the
/// device service gives it. Everything it opens and every picture is counted on the way.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public class BenchOpenCameraRig : IBenchRig
{
    private readonly BenchCameraRig.DriverRoles _driver;
    private readonly IDisposable[] _hardware;

    /// <summary>The real driver over the board's own camera. Nothing is started yet.</summary>
    public BenchOpenCameraRig() : this(MakeTheBoards(TimeProvider.System), new SysfsPiThermometer(),
        new SysfsCameraPower(), TimeProvider.System)
    {
    }

    /// <summary>The same over this hardware, which is the rig's to let go, beside this Pi.</summary>
    private protected BenchOpenCameraRig(CameraParts parts, IPiThermometer pi, ICameraPower power, TimeProvider time)
    {
        _hardware = parts.Owned;

        // One record of the camera's heat for the pictures, the rounds of the watch and the driver.
        var heat = new CameraHeat(HeatLimits.Highest, time);
        var port = new WatchedFeedPort(parts.Port, time);
        var camera = new FedCameraHardware(port, parts.Stills, heat, FeedLimits.Provisional, time);
        _driver = BenchCameraRig.WireUp(camera, time, pi, power);
        Watched = new WatchedCamera(camera, port, parts.Programs, time);
    }

    /// <inheritdoc cref="IBenchRig.Part" />
    public static BenchPart Part => BenchPart.Camera;

    /// <summary>How long the open camera may take to prove itself, as the service gives it.</summary>
    public static TimeSpan QualifyDeadline => new CameraFeedOptions().OpeningDeadline;

    /// <summary>
    /// How long the whole hold may take: the opening, the time that was asked for, the ending of the program and some
    /// room.
    /// </summary>
    public static TimeSpan WholeCheckDeadline =>
        QualifyDeadline + (HoldRequest.ForTheRun?.Length ?? TimeSpan.Zero) + RpicamLimits.Provisional.LongestEnding
        + IBenchRig.Room;

    /// <inheritdoc cref="IBenchRig.StopDeadline" />
    public static TimeSpan StopDeadline => new OrderlyStopOptions().Deadline;

    /// <summary>None outlives its check, which closes the camera itself.</summary>
    public bool HasCallsRunning => false;

    /// <summary>The camera itself, for a check to open and close.</summary>
    internal WatchedCamera Watched { get; }

    /// <summary>The same files the single photos' camera opens.</summary>
    public static IReadOnlyList<string> Nodes(string deviceRoot) => BenchCameraRig.Nodes(deviceRoot);

    /// <summary>Has the driver open the camera for one picture and close it again.</summary>
    public Task QualifyAsync(CancellationToken cancellationToken) => _driver.Start.QualifyAsync(cancellationToken);

    /// <inheritdoc />
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _driver.End.StopAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            foreach (var part in _hardware) part.Dispose();
        }
    }

    /// <summary>The board's camera and its video program, each start of that watched.</summary>
    private static CameraParts MakeTheBoards(TimeProvider time)
    {
        var limits = RpicamLimits.Provisional;
        var programs = new WatchedPrograms();
        var stills = new RpicamCameraHardware(new CameraStillOptions().ToSettings(), limits, time);
        var port = new RpicamFeedPort(stills.Vacancy, new CameraFeedOptions().ToSettings(stills.Settings), limits,
            FeedLimits.Provisional, time, programs.Watching(RpicamFeedPort.BoardsProgram.Start));
        return new CameraParts(port, stills, programs, [port, stills]);
    }

    /// <summary>What a rig is put together from, with what it has to let go, in that order.</summary>
    internal sealed record CameraParts(ICameraFeedPort Port, ICameraHardware Stills, WatchedPrograms Programs,
        IDisposable[] Owned);
}
