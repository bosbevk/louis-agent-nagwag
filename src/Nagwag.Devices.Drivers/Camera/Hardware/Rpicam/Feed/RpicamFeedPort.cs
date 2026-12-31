using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Arguments;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Children;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Running;

namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Feed;

/// <summary>
/// The camera module kept open through Raspberry Pi's video program: one child process an opening, asked to end when
/// its feed is closed and killed only when it doesn't. None is started beside another camera program.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0004-arguments-as-data.md">the framework's ADR 0004: arguments as data</seealso>
public sealed class RpicamFeedPort : ICameraFeedPort, IDisposable
{
    /// <summary>The program, at its fixed place on the board: never a setting, which could name any program.</summary>
    internal const string Executable = "/usr/bin/rpicam-vid";

    /// <summary>How long it waits before it tries once more on a board that had no room for the pictures.</summary>
    private static readonly TimeSpan MemoryPause = TimeSpan.FromSeconds(1);

    /// <summary>How much of the opening's time must be left for that second try to be worth it.</summary>
    private static readonly TimeSpan RoomForAnother = TimeSpan.FromSeconds(3);

    private readonly FeedSettings _settings;
    private readonly RpicamLimits _limits;
    private readonly FeedLimits _feedLimits;
    private readonly TimeProvider _clock;
    private readonly VacancyCheck _vacancy;
    private readonly Func<IReadOnlyList<string>, ICameraChild> _start;
    private readonly ChildReaper _reaper;
    private readonly Lock _gate = new();
    private RpicamFeed? _feed;
    private bool _disposed;

    /// <summary>
    /// The camera on the board, whose single stills this other adapter takes. They look for other programs together.
    /// </summary>
    public RpicamFeedPort(RpicamCameraHardware stills, FeedSettings settings, RpicamLimits limits,
        FeedLimits feedLimits, TimeProvider clock)
        : this(stills.Vacancy, settings, limits, feedLimits, clock, BoardsProgram.Start)
    {
    }

    /// <summary>The camera through whatever child this starts for each opening, once this look finds it free.</summary>
    internal RpicamFeedPort(VacancyCheck vacancy, FeedSettings settings, RpicamLimits limits, FeedLimits feedLimits,
        TimeProvider clock, Func<IReadOnlyList<string>, ICameraChild> start)
    {
        string? outside = limits.FindSettingOutside(settings.Still) ?? settings.FindSettingOutside();
        if (outside is not null) throw new ArgumentOutOfRangeException(outside);

        _vacancy = vacancy;
        _settings = settings;
        _limits = limits;
        _feedLimits = feedLimits;
        _clock = clock;
        _start = start;
        _reaper = new ChildReaper(limits, clock);
    }

    /// <summary>The board's video program, which ends by itself once it is asked to.</summary>
    internal static CameraProgram BoardsProgram { get; } = new(Executable, CanBeAsked: true);

    /// <inheritdoc />
    public bool HoldsAChild => _reaper.HoldsAChild;

    /// <inheritdoc />
    public Task EnsureVacantAsync(CancellationToken cancellationToken) => _vacancy.EnsureVacantAsync(cancellationToken);

    /// <summary>
    /// Starts the program and gives its feed once its first picture is there. A board with no room for the pictures is
    /// tried once more a moment later, if the opening's time allows it.
    /// </summary>
    public async Task<ICameraFeed> OpenAsync(CancellationToken cancellationToken)
    {
        long began = _clock.GetTimestamp();
        try
        {
            return await StartAsync(cancellationToken);
        }
        catch (CaptureFailedException failed) when (failed.Cause is CameraCause.NoCameraMemory && HasRoom(began))
        {
            await Task.Delay(MemoryPause, _clock, cancellationToken);
            return await StartAsync(cancellationToken);
        }
    }

    /// <summary>
    /// Kills a program that is still open, since none may outlive the service, and refuses every opening after. A feed
    /// that was closed in order has left nothing to kill.
    /// </summary>
    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            _feed?.KillUnlessOver();
            _reaper.Dispose();
        }
    }

    /// <summary>Whether the opening that began then has room for the pause and one more try.</summary>
    private bool HasRoom(long began) =>
        _clock.GetElapsedTime(began) + MemoryPause + RoomForAnother <= _feedLimits.LongestOpening;

    /// <summary>
    /// Starts one program and waits for its first picture. When none comes, that program is ended before anyone hears
    /// so, and one that won't go is told for that.
    /// </summary>
    private async Task<RpicamFeed> StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var feed = StartFeed();
        try
        {
            await feed.WaitForFirstAsync(cancellationToken);
            return feed;
        }
        catch (Exception why)
        {
            await feed.DisposeAsync();
            if (!HoldsAChild) throw;

            throw new CaptureFailedException(CameraCause.Unreapable, (why as CaptureFailedException)?.Detail, why)
            {
                SensorCelsius = why switch
                {
                    CaptureFailedException failed => failed.SensorCelsius,
                    FeedCalledOffException calledOff => calledOff.SensorCelsius,
                    _ => null
                }
            };
        }
    }

    /// <summary>
    /// Starts the program, never beside one of its own that is there still. A start that failed carries why.
    /// </summary>
    private RpicamFeed StartFeed()
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_reaper.HoldsAChild) throw new CaptureFailedException(CameraCause.Unreapable);
            if (_feed is { IsOver: false }) throw new InvalidOperationException();

            try
            {
                var child = _start(FeedArguments.For(_settings));
                return _feed = new RpicamFeed(child, _settings.Still.JpegCapBytes, _reaper, _limits, _clock);
            }
            catch (Exception failure)
            {
                throw new CaptureFailedException(CameraCause.StartFailed, null, failure);
            }
        }
    }
}
