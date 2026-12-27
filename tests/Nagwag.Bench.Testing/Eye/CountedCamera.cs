using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Bench.Testing.Eye;

/// <summary>
/// The pretend camera, keeping every order to turn it was given and every picture it took, so a test can see that one
/// never reached it, or reached it twice.
/// </summary>
public sealed class CountedCamera : ICamera
{
    private readonly PretendCamera _pretend = new();
    private readonly Lock _gate = new();
    private readonly List<AimAngles> _orders = [];
    private readonly List<CameraFrame> _taken = [];
    private byte[]? _shown;

    /// <summary>Every order to turn it was given, in order, whatever came of it.</summary>
    public IReadOnlyList<AimAngles> Orders
    {
        get
        {
            lock (_gate)
                return [.. _orders];
        }
    }

    /// <summary>Every picture taken, in order.</summary>
    public IReadOnlyList<CameraFrame> Taken
    {
        get
        {
            lock (_gate)
                return [.. _taken];
        }
    }

    /// <summary>Where an ordered turn really ends, for a head that misses the angle it was given.</summary>
    public AimAngles? StopsAt { get; set; }

    /// <summary>Whether a turn, once done, is never answered: it holds on until whoever asked gives up.</summary>
    public bool KeepsTurnsUnanswered { get; set; }

    /// <inheritdoc />
    public AimAngles Aim => _pretend.Aim;

    /// <inheritdoc />
    public AimReach Reach => _pretend.Reach;

    /// <inheritdoc />
    public PictureLimits Limits => _pretend.Limits;

    /// <summary>No: it has no module to keep open.</summary>
    public bool MayKeepItsModuleOpen => false;

    /// <summary>Turns the head by hand, which is nobody's order.</summary>
    public Task FaceAsync(AimAngles aim) => _pretend.AimAtAsync(aim, CancellationToken.None);

    /// <summary>
    /// Has every picture from now on be this one. Until it is told, each is the first of the pretend camera's own.
    /// </summary>
    public void Show(byte[] picture)
    {
        lock (_gate)
            _shown = picture;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        _pretend.CheckHealthAsync(cancellationToken);

    /// <inheritdoc />
    public async Task AimAtAsync(AimAngles aim, CancellationToken cancellationToken)
    {
        Keep(_orders, aim);
        await _pretend.AimAtAsync(StopsAt ?? aim, cancellationToken);

        if (KeepsTurnsUnanswered)
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<CameraFrame> CaptureAsync(PictureRequest request, CancellationToken cancellationToken)
    {
        var frame = InPlaceOf(await _pretend.CaptureAsync(request, cancellationToken));
        Keep(_taken, frame);
        return frame;
    }

    /// <inheritdoc />
    public Task<SceneLight> ReadSceneLightAsync(CancellationToken cancellationToken) =>
        _pretend.ReadSceneLightAsync(cancellationToken);

    /// <summary>The picture a test shows, taken when this one was, or this one when it shows none.</summary>
    private CameraFrame InPlaceOf(CameraFrame own)
    {
        lock (_gate)
            return _shown is null ? own : new CameraFrame(_shown, own.TakenAtUtc, own.Reading);
    }

    /// <summary>Keeps one more of what a test counts.</summary>
    private void Keep<T>(List<T> kept, T one)
    {
        lock (_gate)
            kept.Add(one);
    }
}
