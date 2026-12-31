using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Open;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Testing.Camera.Opening;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Emulators.Tests.Camera.Opening;

/// <summary>
/// The pretend camera on a fake clock, failed and warmed through the health a test sets. It sends each picture as the
/// clock moves, so nothing here waits in real time.
/// </summary>
internal sealed class OpeningPretendCameraRig : ICameraOpeningRig
{
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 31, 21, 0, 0, TimeSpan.Zero));
    private readonly PretendCamera _camera;

    /// <summary>A pretend camera at rest, every part ok.</summary>
    public OpeningPretendCameraRig(bool withMotors) => _camera = withMotors
        ? new PretendCamera { Clock = _clock }
        : PretendCamera.WithoutMotors(_clock);

    /// <inheritdoc />
    public ICamera Camera => _camera;

    /// <inheritdoc />
    public IStaysOpen Opener => _camera;

    /// <inheritdoc />
    public TimeProvider Clock => _clock;

    /// <inheritdoc />
    public int Openings => _camera.Openings;

    /// <inheritdoc />
    public bool IsProgramThere => _camera.Openings > _camera.Closings;

    /// <inheritdoc />
    public Task SendNextAsync()
    {
        _clock.Advance(ICameraOpeningRig.Pace);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void Rest(TimeSpan time) => _clock.Advance(time);

    /// <inheritdoc />
    public void FailModule() => Answer(PartCondition.Unavailable, PartReason.NoResponse);

    /// <inheritdoc />
    public void WarmUp() => Answer(PartCondition.Degraded, PartReason.Overheated);

    /// <summary>The pretend camera runs nothing, so there is nothing to let go.</summary>
    public ValueTask DisposeAsync() => default;

    /// <summary>Makes the module answer this from now on.</summary>
    private void Answer(PartCondition condition, PartReason reason) =>
        _camera.Answer(new PartHealth(DevicePart.CameraModule, condition, reason));
}
