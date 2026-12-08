using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Messages.Settings;
using Nagwag.Devices.Service.Messages.Settings.Holes;
using Nagwag.Devices.Service.Settings;

namespace Nagwag.Devices.Service.Tests.Settings;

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
        var beyond = new CameraRangeBeyondReachHoles(-35, 40, camera.Reach.Pan.MinDegrees, camera.Reach.Pan.MaxDegrees);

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
                Is.EqualTo(MessageText.Format(SettingsMessage.CameraRangeBeyondReach, beyond)));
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
    /// both registered as aim mounts, the way a device with a camera and a spotlight would hold them.
    /// </summary>
    private static IValidateOptions<CameraOptions> ValidatorBesideAWiderMount(ICamera camera)
    {
        var services = new ServiceCollection();
        services.AddSingleton(camera);
        services.AddSingleton<IAimMount>(camera);
        services.AddSingleton<IAimMount>(new WiderMount());
        services.AddSingleton<IValidateOptions<CameraOptions>, CameraOptionsValidator>();
        return services.BuildServiceProvider().GetRequiredService<IValidateOptions<CameraOptions>>();
    }

    /// <summary>
    /// A mount that turns further than the camera, standing in for the spotlight's; it is never turned, and its health
    /// is never asked.
    /// </summary>
    private sealed class WiderMount : IAimMount
    {
        /// <inheritdoc />
        public AimAngles Aim => AimAngles.Home;

        /// <inheritdoc />
        public AimReach Reach { get; } = new(new AngleRange(-90, 90), new AngleRange(-90, 90));

        /// <inheritdoc />
        public Task AimAtAsync(AimAngles aim, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        /// <inheritdoc />
        public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
