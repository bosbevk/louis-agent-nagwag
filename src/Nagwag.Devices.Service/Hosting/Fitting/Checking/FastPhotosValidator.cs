using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Messages.Settings;
using Nagwag.Devices.Service.Settings.Feed;

namespace Nagwag.Devices.Service.Hosting.Fitting.Checking;

/// <summary>
/// Refuses a start with fast photos of a camera the device doesn't know, since only its own driver is known to keep an
/// open camera's limits. Which sensors must stand beside that driver is <see cref="MovementPhotoValidator"/>'s.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class FastPhotosValidator(Type camera) : IValidateOptions<CameraFeedOptions>
{
    /// <summary>Passes every camera while fast photos are off, and only the two known ones while they are on.</summary>
    public ValidateOptionsResult Validate(string? name, CameraFeedOptions options)
    {
        // The type the camera was given by is read, never what a setting says of it.
        if (!options.FastPhotos || camera == typeof(PretendCamera) || camera == typeof(CameraDriver))
            return ValidateOptionsResult.Success;

        return ValidateOptionsResult.Fail(MessageText.Template(SettingsMessage.FastPhotosOfAnUnknownCamera));
    }
}
