using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting.Sections;
using Nagwag.Bench.Cli.Starting.Sections.Lines;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Telling;

namespace Nagwag.Bench.Cli.Starting;

/// <summary>
/// The limits the chat keeps to, as a person's settings give them: for having a picture read, for taking a photo, for
/// asking how the Eye is, for a photo that opens by itself and for the lines the chat says first.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record ChatLimits(ReadingLimits Reading, PhotoLimits Photos, EyeHealthLimits Health,
    EventPhotoLimits EventPhotos, LineLimits Lines)
{
    /// <summary>The limits these settings give, each at its default where nobody set one.</summary>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static ChatLimits ReadFrom(IConfiguration settings) => new(
        PictureReadingOptions.ReadFrom(settings).ToLimits(),
        EyePhotosOptions.ReadFrom(settings).ToLimits(),
        EyeHealthOptions.ReadFrom(settings).ToLimits(),
        EventPhotosOptions.ReadFrom(settings).ToLimits(),
        ChatLinesOptions.ReadFrom(settings).ToLimits());
}
