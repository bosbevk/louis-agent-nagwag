using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Contract.Measuring;
using Nagwag.Devices.Drivers.Board.Heat;

namespace Nagwag.Devices.Service.Health.Reporting;

/// <summary>
/// Says how warm the device is, for its health. A camera whose heat is watched says it at once; without one it may take
/// as long as the Pi's thermometer is given to answer, so nobody asks it with a lock held.
/// </summary>
public sealed class EyeWarmth(IReportsWarmth? camera, PiTemperatureReader pi, TimeProvider clock)
{
    /// <summary>
    /// Every temperature the device can take, as it stands now. One it can't take is there too, with the reason.
    /// </summary>
    public async Task<WarmthReply> ReadAsync(CancellationToken cancellationToken)
    {
        // The camera's driver knows both temperatures of one moment already, so nobody waits for a read.
        if (camera is not null) return camera.ReadWarmth();

        var read = await pi.ReadAsync(cancellationToken);
        var answeredAt = clock.GetUtcNow();
        return new WarmthReply(answeredAt, [PiChipOf(read, answeredAt)], camera: null);
    }

    /// <summary>The Pi's chip as it travels: the number with the time it was read, or that it can't be read.</summary>
    private TemperatureReply PiChipOf(PiTemperature? read, DateTimeOffset answeredAt)
    {
        if (read is null)
            return new TemperatureReply(Thermometer.PiChip, new MeasurementReply(false, null), readAtUtc: null,
                MissingTemperature.Unreadable, limits: null);

        // The time is worked back from the answer by the number's steady age. So a clock set right in between, by an
        // hour or by years, changes neither the age nor which of the two came first.
        var readAt = answeredAt - read.AgeOn(clock);
        return new TemperatureReply(Thermometer.PiChip, new MeasurementReply(true, read.Celsius), readAt,
            missing: null, limits: null);
    }
}
