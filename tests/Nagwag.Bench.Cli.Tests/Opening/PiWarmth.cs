using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Contract.Measuring;

namespace Nagwag.Bench.Cli.Tests.Opening;

/// <summary>What an Eye says of its warmth: how warm the Pi's chip is, or that it can't be read.</summary>
internal static class PiWarmth
{
    /// <summary>An Eye whose chip can't be read.</summary>
    public static WarmthReply Unread { get; } = new(DateTimeOffset.UnixEpoch,
    [
        new TemperatureReply(Thermometer.PiChip, new MeasurementReply(false, null), readAtUtc: null,
            MissingTemperature.Unreadable, limits: null)
    ], camera: null);

    /// <summary>An Eye whose chip is this warm.</summary>
    public static WarmthReply Reading(double celsius) => new(DateTimeOffset.UnixEpoch,
    [
        new TemperatureReply(Thermometer.PiChip, new MeasurementReply(true, celsius), DateTimeOffset.UnixEpoch,
            missing: null, limits: null)
    ], camera: null);
}
