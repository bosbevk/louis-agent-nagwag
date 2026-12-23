using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Eye;

/// <summary>
/// The pretend camera, keeping every order to turn it was given and every picture it took, so a test can see that one
/// never reached it, or reached it twice.
/// </summary>
internal sealed class CountedCamera : ICamera
{
    private readonly PretendCamera _pretend = new();
    private readonly Lock _gate = new();
    private readonly List<AimAngles> _orders = [];
    private readonly List<CameraFrame> _taken = [];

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

    /// <summary>Turns the head by hand, which is nobody's order.</summary>
    public Task FaceAsync(AimAngles aim) => _pretend.AimAtAsync(aim, CancellationToken.None);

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
    public async Task<CameraFrame> CaptureAsync(CancellationToken cancellationToken)
    {
        var frame = await _pretend.CaptureAsync(cancellationToken);
        Keep(_taken, frame);
        return frame;
    }

    /// <inheritdoc />
    public Task<SceneLight> ReadSceneLightAsync(CancellationToken cancellationToken) =>
        _pretend.ReadSceneLightAsync(cancellationToken);

    /// <summary>Keeps one more of what a test counts.</summary>
    private void Keep<T>(List<T> kept, T one)
    {
        lock (_gate)
            kept.Add(one);
    }
}
