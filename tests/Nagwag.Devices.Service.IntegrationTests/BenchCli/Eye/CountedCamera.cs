using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Eye;

/// <summary>The pretend camera, keeping every picture it took, so a test can see one was never asked for.</summary>
internal sealed class CountedCamera : ICamera
{
    private readonly PretendCamera _pretend = new();
    private readonly Lock _gate = new();
    private readonly List<CameraFrame> _taken = [];

    /// <summary>Every picture taken, in order.</summary>
    public IReadOnlyList<CameraFrame> Taken
    {
        get
        {
            lock (_gate)
                return [.. _taken];
        }
    }

    /// <inheritdoc />
    public AimAngles Aim => _pretend.Aim;

    /// <inheritdoc />
    public AimReach Reach => _pretend.Reach;

    /// <inheritdoc />
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        _pretend.CheckHealthAsync(cancellationToken);

    /// <inheritdoc />
    public Task AimAtAsync(AimAngles aim, CancellationToken cancellationToken) =>
        _pretend.AimAtAsync(aim, cancellationToken);

    /// <inheritdoc />
    public async Task<CameraFrame> CaptureAsync(CancellationToken cancellationToken)
    {
        var frame = await _pretend.CaptureAsync(cancellationToken);
        Keep(frame);
        return frame;
    }

    /// <inheritdoc />
    public Task<SceneLight> ReadSceneLightAsync(CancellationToken cancellationToken) =>
        _pretend.ReadSceneLightAsync(cancellationToken);

    /// <summary>Keeps a picture taken.</summary>
    private void Keep(CameraFrame frame)
    {
        lock (_gate)
            _taken.Add(frame);
    }
}
