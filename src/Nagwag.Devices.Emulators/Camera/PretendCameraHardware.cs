using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Emulators.Camera.Sensor;

namespace Nagwag.Devices.Emulators.Camera;

/// <summary>
/// The camera module's hardware with no camera behind it: each still is the first of the pretend camera's own night
/// pictures, given as a copy of its own, cool and with no sensor time unless a test says otherwise. A test fails
/// every still from a moment on with a cause, mends them, holds the next still so it won't end, and sees what each was
/// asked for with.
/// </summary>
/// <remarks>
/// Fowler's fake, at the camera driver's port: the driver that will run on the bench runs over it unchanged, so its
/// qualification, its failures and its stop are proved before the camera arrives. Like the real port, a still asked
/// with a token already cancelled starts nothing, and one called off ends only once nothing is left running, with its
/// picture when that came whole.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0001-three-standing-rules.md">decision record 0001: every device tool has a pretend twin, built first</seealso>
public sealed class PretendCameraHardware : ICameraHardware
{
    /// <summary>How warm a pretend camera's chip is until a test says otherwise, in °C: cool enough for all.</summary>
    internal const double UsualCelsius = 40;

    private readonly Lock _gate = new();
    private readonly Lazy<byte[]> _still = new(ReadFirstPicture);
    private readonly List<PictureRequest> _requests = [];
    private (CameraCause Cause, double? SensorCelsius)? _failing;
    private HeldCapture? _hold;
    private DateTimeOffset? _sensorTime;
    private double? _sensorCelsius = UsualCelsius;
    private bool _holdsAChild;
    private CaptureFailedException? _anotherProgram;

    /// <summary>No: it takes single stills alone.</summary>
    public bool CanStayOpen => false;

    /// <summary>None: whoever takes its stills tells the heat of them.</summary>
    public CameraHeat? OwnHeat => null;

    /// <summary>
    /// Whether a still failed as unreapable and hasn't been mended since: that child is held, as the real port holds
    /// one it couldn't end.
    /// </summary>
    public bool HoldsAChild
    {
        get
        {
            lock (_gate)
                return _holdsAChild;
        }
    }

    /// <summary>None: it keeps no camera open, so there is none to lose.</summary>
    public CameraLoss? Lost => null;

    /// <summary>How many stills were started, each asked with a token not yet cancelled.</summary>
    public int StillsStarted
    {
        get
        {
            lock (_gate)
                return _requests.Count;
        }
    }

    /// <summary>The lens, which a test tells what comes of each still's focus.</summary>
    public PretendLens Lens { get; } = new();

    /// <summary>The image sensor, which a test tells what it says of each still's light and framing.</summary>
    public PretendImageSensor Sensor { get; } = new();

    /// <summary>What each still that was started was asked for with, in the order they started.</summary>
    public IReadOnlyList<PictureRequest> Requests
    {
        get
        {
            lock (_gate)
                return [.. _requests];
        }
    }

    /// <summary>
    /// Makes every still from now on fail with this cause, until the stills are mended. It fails after the camera had
    /// said that it is this warm, or before it said anything of that.
    /// </summary>
    public void Fail(CameraCause cause, double? celsius = null)
    {
        lock (_gate)
            _failing = (cause, celsius);
    }

    /// <summary>Makes the stills work again from now on, a child still held gone too.</summary>
    public void Mend()
    {
        lock (_gate)
        {
            _failing = null;
            _holdsAChild = false;
        }
    }

    /// <summary>
    /// Holds the next still until the test ends it; called off, it gives no picture at once, as a still that was given
    /// up before its program began.
    /// </summary>
    public HeldCapture Hold() => SetHold(new HeldCapture(heedsCallOff: true));

    /// <summary>
    /// Holds the next still until the test ends it, whatever its call-off, as the real camera's child runs on.
    /// </summary>
    public HeldCapture HoldPastItsCallOff() => SetHold(new HeldCapture(heedsCallOff: false));

    /// <summary>
    /// Makes every look from now on find another camera program there, as this failure tells it, or none. A still asked
    /// for meanwhile fails with it and starts nothing, as the real port's does.
    /// </summary>
    public void SetAnotherProgram(CaptureFailedException? found)
    {
        lock (_gate)
            _anotherProgram = found;
    }

    /// <inheritdoc />
    public CaptureFailedException? FindAnotherProgram()
    {
        lock (_gate)
            return _anotherProgram;
    }

    /// <summary>Makes every still from now on carry this sensor time, or none.</summary>
    public void SetSensorTime(DateTimeOffset? at)
    {
        lock (_gate)
            _sensorTime = at;
    }

    /// <summary>
    /// Makes every still from now on say that the camera's chip is this warm, or say nothing of it. Any number is
    /// taken, one that no camera can have too, since refusing that is the reader's work.
    /// </summary>
    public void SetSensorCelsius(double? celsius)
    {
        lock (_gate)
            _sensorCelsius = celsius;
    }

    /// <inheritdoc />
    public Task<CameraStill> ProveAsync(CancellationToken cancellationToken) =>
        CaptureStillAsync(PictureRequest.Usual, cancellationToken);

    /// <inheritdoc />
    public async Task<CameraStill> CaptureStillAsync(PictureRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (hold, failing, sensorTime, sensorCelsius) = Start(request);
        try
        {
            if (hold is not null)
                await hold.WaitAsync(cancellationToken);
            if (failing is { } failure)
                throw new CaptureFailedException(failure.Cause) { SensorCelsius = failure.SensorCelsius };
        }
        catch (CaptureFailedException failed) when (failed.Cause == CameraCause.Unreapable)
        {
            // Held before the still ends, as the real port does it, so whoever sees the failure sees the child too.
            HoldTheChild();
            throw;
        }

        // As the real port does, it is given though its caller may have left meanwhile. Any distance is taken: the
        // limits are the driver's to keep, and a check here would hide a driver without one.
        var reading = Sensor.AddTo(Lens.Read(request.Focus), request);
        return new CameraStill([.. _still.Value], sensorTime, reading)
        {
            SensorCelsius = sensorCelsius
        };
    }

    /// <inheritdoc />
    public Task StopAsync() => Task.CompletedTask;

    /// <summary>Keeps that a still's child couldn't be ended, until the stills are mended.</summary>
    private void HoldTheChild()
    {
        lock (_gate)
            _holdsAChild = true;
    }

    /// <summary>Sets the hold the next still takes; a second before the first is reached is refused.</summary>
    private HeldCapture SetHold(HeldCapture held)
    {
        lock (_gate)
        {
            if (_hold is not null)
                throw new InvalidOperationException();
            _hold = held;
        }

        return held;
    }

    /// <summary>
    /// Keeps what a still is started with, and takes the hold set on it, the failure that holds now, and the sensor
    /// time and the temperature it carries; while a child is held it refuses the still, starting none.
    /// </summary>
    private (HeldCapture? Hold, (CameraCause Cause, double? SensorCelsius)? Failing, DateTimeOffset? SensorTime,
        double? SensorCelsius) Start(PictureRequest request)
    {
        lock (_gate)
        {
            if (_holdsAChild)
                throw new CaptureFailedException(CameraCause.Unreapable);
            if (_anotherProgram is { } found)
                throw found;
            _requests.Add(request);
            var hold = _hold;
            _hold = null;
            return (hold, _failing, _sensorTime, _sensorCelsius);
        }
    }

    /// <summary>The first of the pretend camera's night pictures, by name, read once.</summary>
    internal static byte[] ReadFirstPicture()
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "Camera", "Pictures");
        var first = Directory.EnumerateFiles(folder, "*.jpg").Order(StringComparer.Ordinal).First();
        return File.ReadAllBytes(first);
    }
}
