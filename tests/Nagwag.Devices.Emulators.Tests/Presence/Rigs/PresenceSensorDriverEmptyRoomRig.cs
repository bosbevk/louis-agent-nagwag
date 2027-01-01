using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Testing.Presence.Rigs;
using Nagwag.Devices.Drivers.Presence.Radar.Reports;

namespace Nagwag.Devices.Emulators.Tests.Presence.Rigs;

/// <summary>
/// The real presence driver in an empty room: both lines low and the radar heard, its frames seeing nobody, so nobody
/// is there, at 0 metres, nothing is warm, and the radar is ok.
/// </summary>
public sealed class PresenceSensorDriverEmptyRoomRig : IPresenceMovementRig
{
    private static readonly RadarReport Nobody = new(RadarTargetState.None, 0, 0, 0, 0, 0);

    private readonly PresenceSensorDriverScene _scene =
        PresenceSensorDriverScene.StartWithRadarHeard(pirHigh: false, radarOutHigh: false, Nobody);

    /// <inheritdoc />
    public IPresenceSensor Sensor => _scene.Driver;

    /// <summary>The radar's frames keep reaching the driver.</summary>
    public bool RadarIsHeard => true;

    /// <inheritdoc />
    public Task MoveAsync() => _scene.RaiseHeatLineAsync();

    /// <inheritdoc />
    public Task RestAsync() => _scene.RestHeatLineAsync();

    /// <summary>Stops the frames and signals the driver's loops to end.</summary>
    public ValueTask DisposeAsync() => _scene.DisposeAsync();
}
