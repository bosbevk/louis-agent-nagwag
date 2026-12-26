using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Testing.Presence.Rigs;
using Nagwag.Devices.Drivers.Presence.Radar.Reports;

namespace Nagwag.Devices.Emulators.Tests.Presence.Rigs;

/// <summary>
/// The real presence driver with someone in front of it: both lines high and the radar heard, its frames seeing
/// someone moving a metre and a half off, so they are there at 1.5 metres, warm, and the radar is ok.
/// </summary>
public sealed class PresenceSensorDriverSomeoneThereRig : IPresenceRig
{
    private static readonly RadarReport SomeoneAt150 = new(RadarTargetState.Moving, 150, 60, 0, 0, 150);

    private readonly PresenceSensorDriverScene _scene =
        PresenceSensorDriverScene.StartWithRadarHeard(pirHigh: true, radarOutHigh: true, SomeoneAt150);

    /// <inheritdoc />
    public IPresenceSensor Sensor => _scene.Driver;

    /// <summary>The radar's frames keep reaching the driver.</summary>
    public bool RadarIsHeard => true;

    /// <summary>Stops the frames and signals the driver's loops to end.</summary>
    public ValueTask DisposeAsync() => _scene.DisposeAsync();
}
