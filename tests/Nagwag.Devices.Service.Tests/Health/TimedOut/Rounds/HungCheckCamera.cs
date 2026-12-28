using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Service.Tests.Health.TimedOut.Rounds;

/// <summary>
/// A camera that turns and takes pictures as the pretend one does, but whose every health check, once the test says
/// so, hangs until its caller calls it off.
/// </summary>
internal sealed class HungCheckCamera : ICamera
{
    private readonly PretendCamera _camera = new();
    private readonly Lock _gate = new();
    private bool _hangs;
    private int _hung;
    private int _hangingNow;
    private int _mostAtOnce;

    /// <summary>How many checks have hung so far.</summary>
    public int Hung
    {
        get
        {
            lock (_gate)
                return _hung;
        }
    }

    /// <summary>The most checks that ever hung side by side.</summary>
    public int MostAtOnce
    {
        get
        {
            lock (_gate)
                return _mostAtOnce;
        }
    }

    /// <inheritdoc />
    public AimAngles Aim => _camera.Aim;

    /// <inheritdoc />
    public AimReach Reach => _camera.Reach;

    /// <inheritdoc />
    public PictureLimits Limits => _camera.Limits;

    /// <inheritdoc />
    public bool MayKeepItsModuleOpen => _camera.MayKeepItsModuleOpen;

    /// <summary>Makes every check hang from now on.</summary>
    public void HangChecks()
    {
        lock (_gate)
            _hangs = true;
    }

    /// <inheritdoc />
    public Task AimAtAsync(AimAngles aim, CancellationToken cancellationToken) =>
        _camera.AimAtAsync(aim, cancellationToken);

    /// <inheritdoc />
    public Task<CameraFrame> CaptureAsync(PictureRequest request, CancellationToken cancellationToken) =>
        _camera.CaptureAsync(request, cancellationToken);

    /// <inheritdoc />
    public Task<SceneLight> ReadSceneLightAsync(CancellationToken cancellationToken) =>
        _camera.ReadSceneLightAsync(cancellationToken);

    /// <summary>Answers as the pretend camera does, or hangs until it is called off.</summary>
    public async Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken)
    {
        if (!TryStartHanging())
            return await _camera.CheckHealthAsync(cancellationToken);

        try
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return [];
        }
        finally
        {
            StopHanging();
        }
    }

    /// <summary>Counts one more check that hangs, if they do.</summary>
    private bool TryStartHanging()
    {
        lock (_gate)
        {
            if (!_hangs)
                return false;

            _hung++;
            _hangingNow++;
            _mostAtOnce = Math.Max(_mostAtOnce, _hangingNow);
            return true;
        }
    }

    /// <summary>Counts a check as called off.</summary>
    private void StopHanging()
    {
        lock (_gate)
            _hangingNow--;
    }
}
