using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Contract.Measuring;
using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Emulators.Board;
using Nagwag.Devices.Service.Health.Reporting;

namespace Nagwag.Devices.Service.Tests;

/// <summary>How warm a device is, for a test that looks at something else in its health.</summary>
internal static class PiWarmth
{
    /// <summary>A device whose own chip can't be read.</summary>
    public static WarmthReply Unread { get; } = new(DateTimeOffset.UnixEpoch,
    [
        new TemperatureReply(Thermometer.PiChip, new MeasurementReply(false, null), null,
            MissingTemperature.Unreadable, limits: null)
    ], camera: null);

    /// <summary>What a health resource asks, over a pretend thermometer that answers at once.</summary>
    public static EyeWarmth Pretend() =>
        new(camera: null, new PiTemperatureReader(new PretendPiThermometer(), TimeProvider.System),
            TimeProvider.System);
}
