using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Service.Frames.Strip;
using Nagwag.Devices.Service.Frames.Strip.Drawing;
using Nagwag.Devices.Service.Frames.Strip.Words;
using Nagwag.Devices.Service.Messages.Strip;
using Nagwag.Devices.Service.Settings;

namespace Nagwag.Devices.Service.Hosting.Fitting;

/// <summary>
/// The strip under the camera's photos, once the service's settings, log and clock exist. Nothing about it can stop the
/// service's start.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0137-a-host-composes-through-one-builder.md">the framework's ADR 0137: the shape of a builder</seealso>
internal static class FittedStrip
{
    /// <summary>What puts the strip under each photo, or none on a device whose strip is switched off.</summary>
    public static FrameStrip? CreateStrip(IServiceProvider services, bool isPretendCamera)
    {
        // Drawing hasn't been tried on the board yet, so a real camera's photos come without a strip.
        if (!isPretendCamera) return null;

        var logger = services.GetRequiredService<ILogger<FrameStrip>>();
        return new FrameStrip(new JoinedStripPainter(), FindWords(services, isPretendCamera, logger),
            StripLimits.Default, services.GetRequiredService<TimeProvider>(), logger);
    }

    /// <summary>
    /// What a strip says of a photo's moment, or nothing when this computer doesn't know the zone its settings name,
    /// which is told once, here.
    /// </summary>
    private static Func<DateTimeOffset, StripWords>? FindWords(
        IServiceProvider services, bool isPretendCamera, ILogger logger)
    {
        var name = services.GetRequiredService<IOptions<DeviceOptions>>().Value.TimeZone;
        if (TimeZoneInfo.TryFindSystemTimeZoneById(name, out var zone))
            return new StripLabel(zone, isPretendCamera).WordsFor;

        // Told through the strip's own log, which never throws. What stands in the setting is never repeated.
        new StripLog(logger).TellMissing(
            StripMessage.ZoneUnknown, MessageText.Template(StripMessage.ZoneUnknown));
        return null;
    }
}
