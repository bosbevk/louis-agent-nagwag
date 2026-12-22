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
/// The camera's ranges are checked each axis on its own, against the camera's own reach on that axis, even in a device
/// that has another part that turns, on its own mount, registered after the camera. Each refusal
/// names its axis and that axis's own two keys.
/// </summary>
public class CameraOptionsValidatorTests
{
    /// <summary>A range past the camera's reach is refused, though the other mount could turn that far.</summary>
    [TestCase(AimAxis.Pan, "pan", "Camera:Pan:MinDegrees", "Camera:Pan:MaxDegrees")]
    [TestCase(AimAxis.Tilt, "tilt", "Camera:Tilt:MinDegrees", "Camera:Tilt:MaxDegrees")]
    public void ARangePastTheCamerasReach_IsRefused_ThoughAnotherMountReachesIt(
        AimAxis axis, string wire, string minKey, string maxKey)
    {
        var validator = ValidatorBesideAWiderMount(new PretendCamera());
        var beyond = new CameraRangeBeyondReachHoles(wire, minKey, -35, maxKey, 40, -35, 35);

        var result = validator.Validate(Options.DefaultName, With(axis, -35, 40));

        Assert.That(result.FailureMessage,
            Is.EqualTo(MessageText.Format(SettingsMessage.CameraRangeBeyondReach, beyond)));
    }

    /// <summary>
    /// A range that runs from a higher angle to a lower one, or the same twice, is refused on either axis.
    /// </summary>
    [TestCase(AimAxis.Pan, "pan", "Camera:Pan:MinDegrees", "Camera:Pan:MaxDegrees", 20, -20)]
    [TestCase(AimAxis.Tilt, "tilt", "Camera:Tilt:MinDegrees", "Camera:Tilt:MaxDegrees", 20, -20)]
    [TestCase(AimAxis.Tilt, "tilt", "Camera:Tilt:MinDegrees", "Camera:Tilt:MaxDegrees", 10, 10)]
    public void ABackwardsRange_IsRefused(AimAxis axis, string wire, string minKey, string maxKey, int min, int max)
    {
        var validator = ValidatorBesideAWiderMount(new PretendCamera());
        var backwards = new CameraRangeBackwardsHoles(wire, minKey, min, maxKey, max);

        var result = validator.Validate(Options.DefaultName, With(axis, min, max));

        Assert.That(result.FailureMessage,
            Is.EqualTo(MessageText.Format(SettingsMessage.CameraRangeBackwards, backwards)));
    }

    /// <summary>A range that leaves out the home angle, 0, is refused on either axis, however near it ends.</summary>
    [TestCase(AimAxis.Pan, "pan", "Camera:Pan:MinDegrees", "Camera:Pan:MaxDegrees", 5, 30)]
    [TestCase(AimAxis.Tilt, "tilt", "Camera:Tilt:MinDegrees", "Camera:Tilt:MaxDegrees", 5, 30)]
    [TestCase(AimAxis.Tilt, "tilt", "Camera:Tilt:MinDegrees", "Camera:Tilt:MaxDegrees", -30, -1)]
    public void ARangeWithoutHome_IsRefused(AimAxis axis, string wire, string minKey, string maxKey, int min, int max)
    {
        var validator = ValidatorBesideAWiderMount(new PretendCamera());
        var withoutHome = new CameraRangeWithoutHomeHoles(wire, minKey, min, maxKey, max);

        var result = validator.Validate(Options.DefaultName, With(axis, min, max));

        Assert.That(result.FailureMessage,
            Is.EqualTo(MessageText.Format(SettingsMessage.CameraRangeWithoutHome, withoutHome)));
    }

    /// <summary>A tilt refused names the tilt's keys and never the pan's, so the reader fixes the right one.</summary>
    [Test]
    public void ATiltRefusal_NamesNoPanKey()
    {
        var validator = ValidatorBesideAWiderMount(new PretendCamera());

        var result = validator.Validate(Options.DefaultName, With(AimAxis.Tilt, 20, -20));

        Assert.That(result.FailureMessage, Does.Contain("Camera:Tilt:MinDegrees").And.Not.Contain("Camera:Pan"));
    }

    /// <summary>
    /// Ranges inside the camera's reach pass beside the other mount, a lopsided tilt too: no symmetry is assumed.
    /// </summary>
    [TestCase(-35, 35, -35, 35)]
    [TestCase(-20, 20, -10, 30)]
    [TestCase(0, 10, -10, 0)]
    public void RangesInsideTheCamerasReach_Pass_BesideAnotherMount(int panMin, int panMax, int tiltMin, int tiltMax)
    {
        var validator = ValidatorBesideAWiderMount(new PretendCamera());
        var inside = new CameraOptions
        {
            Pan = new AngleRangeOptions
            {
                MinDegrees = panMin,
                MaxDegrees = panMax
            },
            Tilt = new AngleRangeOptions
            {
                MinDegrees = tiltMin,
                MaxDegrees = tiltMax
            }
        };

        var result = validator.Validate(Options.DefaultName, inside);

        Assert.That(result.Succeeded, Is.True, result.FailureMessage);
    }

    /// <summary>A camera's deadline the device's clock can't make is refused, naming its own key.</summary>
    [TestCase("Camera:CaptureDeadline", 0)]
    [TestCase("Camera:AimDeadline", 0)]
    [TestCase("Camera:CaptureDeadline", -1)]
    public void ADeadlineTheClockCantMake_IsRefused_NamingItsKey(string key, int milliseconds)
    {
        var validator = ValidatorBesideAWiderMount(new PretendCamera());
        var deadline = TimeSpan.FromMilliseconds(milliseconds);
        var outside = new CameraDeadlineOutsideLimitsHoles(key, deadline, WaitLimits.Shortest, WaitLimits.Longest);

        var result = validator.Validate(Options.DefaultName, WithDeadline(key, deadline));

        Assert.That(result.FailureMessage,
            Is.EqualTo(MessageText.Format(SettingsMessage.CameraDeadlineOutsideLimits, outside)));
    }

    /// <summary>Each deadline at either end of the waits the clock can make passes.</summary>
    [TestCase("Camera:CaptureDeadline")]
    [TestCase("Camera:AimDeadline")]
    public void ADeadlineAtEitherEndOfTheClocksWaits_Passes(string key)
    {
        var validator = ValidatorBesideAWiderMount(new PretendCamera());

        var shortest = validator.Validate(Options.DefaultName, WithDeadline(key, WaitLimits.Shortest));
        var longest = validator.Validate(Options.DefaultName, WithDeadline(key, WaitLimits.Longest));

        Assert.Multiple(() =>
        {
            Assert.That(shortest.Succeeded, Is.True, shortest.FailureMessage);
            Assert.That(longest.Succeeded, Is.True, longest.FailureMessage);
        });
    }

    /// <summary>Settings that set only the deadline this key names, the rest at their defaults.</summary>
    private static CameraOptions WithDeadline(string key, TimeSpan deadline) =>
        key == CameraOptions.CaptureDeadlineKey
            ? new CameraOptions { CaptureDeadline = deadline }
            : new CameraOptions { AimDeadline = deadline };

    /// <summary>Settings that set only this axis's range, the other at its defaults.</summary>
    private static CameraOptions With(AimAxis axis, int min, int max)
    {
        var range = new AngleRangeOptions
        {
            MinDegrees = min,
            MaxDegrees = max
        };
        return axis == AimAxis.Pan ? new CameraOptions { Pan = range } : new CameraOptions { Tilt = range };
    }

    /// <summary>
    /// The camera's validator from a container that holds the camera and, after it, a mount that turns -90 to 90,
    /// both registered as aim mounts, the way a device with a camera and a second part that turns would hold them.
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
    /// A mount that turns further than the camera's; it is never turned, and its health is never asked.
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
