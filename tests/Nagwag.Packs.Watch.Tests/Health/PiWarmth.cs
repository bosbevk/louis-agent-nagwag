using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Contract.Measuring;

namespace Nagwag.Packs.Watch.Tests.Health;

/// <summary>What an Eye says of its warmth: how warm the Pi's chip is, or that it can't be read.</summary>
internal static class PiWarmth
{
    private static readonly DateTimeOffset AnsweredAt = new(2027, 1, 10, 18, 0, 7, TimeSpan.Zero);

    /// <summary>An Eye whose chip can't be read.</summary>
    public static WarmthReply Unread { get; } = new(AnsweredAt,
    [
        new TemperatureReply(Thermometer.PiChip, new MeasurementReply(false, null), readAtUtc: null,
            MissingTemperature.Unreadable, limits: null)
    ], camera: null);

    /// <summary>An Eye whose chip was this warm six seconds before it answered.</summary>
    public static WarmthReply Reading(double celsius) => new(AnsweredAt,
    [
        new TemperatureReply(Thermometer.PiChip, new MeasurementReply(true, celsius), AnsweredAt.AddSeconds(-6),
            missing: null, limits: null)
    ], camera: null);
}
