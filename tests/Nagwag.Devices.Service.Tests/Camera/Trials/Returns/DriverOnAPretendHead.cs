using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Contract.Stopping;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Service.Tests.Camera.Trials.Returns;

/// <summary>
/// A real camera's driver on the pretend camera's head, for a device that turns. The driver takes the pictures and owes
/// the trials, and everything of the head is the pretend camera's.
/// </summary>
internal sealed class DriverOnAPretendHead(CameraDriver driver)
    : ICamera, IQualifies, IProvesAgain, IReportsWarmth, IStops
{
    private readonly PretendCamera _head = new();

    /// <summary>Breaks the head for good, so the device sits in Fault while its camera's module works.</summary>
    public DriverOnAPretendHead WithABrokenHead()
    {
        _head.Answer(new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, PartReason.HardwareFault));
        return this;
    }

    /// <inheritdoc />
    public AimAngles Aim => _head.Aim;

    /// <inheritdoc />
    public AimReach Reach => _head.Reach;

    /// <inheritdoc />
    public PictureLimits Limits => driver.Limits;

    /// <inheritdoc />
    public bool MayKeepItsModuleOpen => driver.MayKeepItsModuleOpen;

    /// <inheritdoc />
    public bool IsTrialDue => driver.IsTrialDue;

    /// <inheritdoc />
    public Task AimAtAsync(AimAngles aim, CancellationToken cancellationToken) =>
        _head.AimAtAsync(aim, cancellationToken);

    /// <inheritdoc />
    public Task<CameraFrame> CaptureAsync(PictureRequest request, CancellationToken cancellationToken) =>
        driver.CaptureAsync(request, cancellationToken);

    /// <inheritdoc />
    public Task<SceneLight> ReadSceneLightAsync(CancellationToken cancellationToken) =>
        driver.ReadSceneLightAsync(cancellationToken);

    /// <summary>The module's health from the driver, and the head's from the pretend camera.</summary>
    public async Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken)
    {
        var ofTheDriver = await driver.CheckHealthAsync(cancellationToken);
        var ofTheHead = await _head.CheckHealthAsync(cancellationToken);
        return
        [
            ofTheDriver.Single(health => health.Part == DevicePart.CameraModule),
            ofTheHead.Single(health => health.Part == DevicePart.HeadPosition)
        ];
    }

    /// <inheritdoc />
    public WarmthReply ReadWarmth() => driver.ReadWarmth();

    /// <inheritdoc />
    public Task QualifyAsync(CancellationToken cancellationToken) => driver.QualifyAsync(cancellationToken);

    /// <inheritdoc />
    public Task<bool> TakeTrialAsync(CancellationToken cancellationToken) => driver.TakeTrialAsync(cancellationToken);

    /// <inheritdoc />
    public void KeepTimeout(IReadOnlyList<DevicePart> parts) => driver.KeepTimeout(parts);

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken) => driver.StopAsync(cancellationToken);
}
