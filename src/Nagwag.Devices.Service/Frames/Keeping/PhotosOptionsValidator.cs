using Microsoft.Extensions.Options;
using Nagwag.Devices.Service.Settings.Ranges;

namespace Nagwag.Devices.Service.Frames.Keeping;

/// <summary>Checks as the service starts that each number for the kept photos is in its range.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed class PhotosOptionsValidator : IValidateOptions<PhotosOptions>
{
    /// <summary>Passes numbers inside their ranges, and names each that isn't.</summary>
    public ValidateOptionsResult Validate(string? name, PhotosOptions options) =>
        RangeRefusal.ResultOf(
            RangeRefusal.Find(
                PhotosOptions.KeyOf(nameof(PhotosOptions.MaxAge)), options.MaxAge, FrameLimits.MaxAgeRange),
            RangeRefusal.Find(
                PhotosOptions.KeyOf(nameof(PhotosOptions.MaxFrames)), options.MaxFrames, FrameLimits.MaxFramesRange),
            RangeRefusal.Find(
                PhotosOptions.KeyOf(nameof(PhotosOptions.MaxBytes)), options.MaxBytes, FrameLimits.MaxBytesRange));
}
