using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Testing.Presence.Rigs;
using Nagwag.Devices.Drivers.Presence.Radar.Reports;

namespace Nagwag.Devices.Emulators.Tests.Presence.Rigs;

/// <summary>
/// The real presence driver with someone in front of it: both lines high and the radar heard, its frames seeing
/// someone moving a metre and a half off, so they are there at 1.5 metres, warm, and the radar is ok. A test can
/// break either sensor.
/// </summary>
public sealed class PresenceSensorDriverSomeoneThereRig : IPresenceFaultRig
{
    private static readonly RadarReport SomeoneAt150 = new(RadarTargetState.Moving, 150, 60, 0, 0, 150);

    private readonly PresenceSensorDriverScene _scene =
        PresenceSensorDriverScene.StartWithRadarHeard(pirHigh: true, radarOutHigh: true, SomeoneAt150);

    /// <inheritdoc />
    public IPresenceSensor Sensor => _scene.Driver;

    /// <summary>The radar's frames keep reaching the driver.</summary>
    public bool RadarIsHeard => true;

    /// <summary>The radar's frames stop, or the heat sensor's line can't be read, from now on.</summary>
    public void Break(DevicePart part)
    {
        switch (part)
        {
            case DevicePart.Radar:
                _scene.StopRadarFrames();
                break;
            case DevicePart.HeatSensor:
                _scene.FailHeatLine();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(part));
        }
    }

    /// <summary>Stops the frames and signals the driver's loops to end.</summary>
    public ValueTask DisposeAsync() => _scene.DisposeAsync();
}
