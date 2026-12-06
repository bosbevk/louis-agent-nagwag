using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Messages.Start;
using Nagwag.Devices.Service.Messages.Start.Holes;

namespace Nagwag.Devices.Service.Tests.Hosting;

/// <summary>
/// The camera's range is checked against the camera's own reach, even in a device that has another part that pans,
/// such as a spotlight on its own mount, registered after the camera.
/// </summary>
public class CameraOptionsValidatorTests
{
    /// <summary>A range past the camera's reach is refused, though the other mount could turn that far.</summary>
    [Test]
    public void ARangePastTheCamerasReach_IsRefused_ThoughAnotherMountReachesIt()
    {
        var camera = new PretendCamera();
        var validator = ValidatorBesideAWiderMount(camera);
        var beyond = new CameraRangeBeyondReachHoles(-35, 40, camera.Reach.MinDegrees, camera.Reach.MaxDegrees);

        var pastTheCamera = new CameraOptions
        {
            MinDegrees = -35,
            MaxDegrees = 40
        };

        var result = validator.Validate(Options.DefaultName, pastTheCamera);

        Assert.Multiple(() =>
        {
            Assert.That(result.Failed, Is.True);
            Assert.That(result.FailureMessage,
                Is.EqualTo(MessageText.Format(DeviceServiceStartMessage.CameraRangeBeyondReach, beyond)));
        });
    }

    /// <summary>A range inside the camera's reach passes beside the other mount.</summary>
    [Test]
    public void ARangeInsideTheCamerasReach_Passes_BesideAnotherMount()
    {
        var validator = ValidatorBesideAWiderMount(new PretendCamera());

        var theCamerasReach = new CameraOptions
        {
            MinDegrees = -35,
            MaxDegrees = 35
        };

        var result = validator.Validate(Options.DefaultName, theCamerasReach);

        Assert.That(result.Succeeded, Is.True);
    }

    /// <summary>
    /// The camera's validator from a container that holds the camera and, after it, a mount that turns -90 to 90,
    /// both registered as pan mounts, the way a device with a camera and a spotlight would hold them.
    /// </summary>
    private static IValidateOptions<CameraOptions> ValidatorBesideAWiderMount(ICamera camera)
    {
        var services = new ServiceCollection();
        services.AddSingleton(camera);
        services.AddSingleton<IPanMount>(camera);
        services.AddSingleton<IPanMount>(new WiderMount());
        services.AddSingleton<IValidateOptions<CameraOptions>, CameraOptionsValidator>();
        return services.BuildServiceProvider().GetRequiredService<IValidateOptions<CameraOptions>>();
    }

    /// <summary>
    /// A mount that turns further than the camera, standing in for the spotlight's; it is never turned, and its health
    /// is never asked.
    /// </summary>
    private sealed class WiderMount : IPanMount
    {
        /// <inheritdoc />
        public int Degrees => 0;

        /// <inheritdoc />
        public PanLimits Reach { get; } = new(-90, 90);

        /// <inheritdoc />
        public Task PanToAsync(int degrees, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        /// <inheritdoc />
        public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
