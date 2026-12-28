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
    /// <summary>What puts the strip under each photo, which says "Pretend" when no real camera took it.</summary>
    public static FrameStrip CreateStrip(IServiceProvider services, bool isPretendCamera)
    {
        var logger = services.GetRequiredService<ILogger<FrameStrip>>();
        return new FrameStrip(new JoinedStripPainter(), FindWords(services, isPretendCamera, logger),
            StripLimits.Default, services.GetRequiredService<TimeProvider>(), logger);
    }

    /// <summary>
    /// What a strip says of a photo's moment, or nothing when the settings name no zone or one this computer doesn't
    /// know, which is told once, here.
    /// </summary>
    private static Func<DateTimeOffset, StripWords>? FindWords(
        IServiceProvider services, bool isPretendCamera, ILogger logger)
    {
        var name = services.GetRequiredService<IOptions<DeviceOptions>>().Value.TimeZone;
        // An empty name is never looked up, since what each system makes of one differs.
        if (!string.IsNullOrWhiteSpace(name) && TimeZoneInfo.TryFindSystemTimeZoneById(name, out var zone))
            return new StripLabel(zone, isPretendCamera).WordsFor;

        // Told through the strip's own log, which never throws. What stands in the setting is never repeated.
        new StripLog(logger).TellMissing(
            StripMessage.ZoneUnknown, MessageText.Template(StripMessage.ZoneUnknown));
        return null;
    }
}
