using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Testing.Presence.Rigs;

namespace Nagwag.Devices.Emulators.Tests.Presence.Rigs;

/// <summary>
/// The real presence driver with a radar it has never heard: no frame sent, its line high and the heat sensor's low,
/// so the line alone says someone is there, at no distance, and the radar is not ok.
/// </summary>
public sealed class PresenceSensorDriverUnheardRadarRig : IPresenceRig
{
    private readonly PresenceSensorDriverScene _scene =
        PresenceSensorDriverScene.StartWithRadarUnheard(pirHigh: false, radarOutHigh: true);

    /// <inheritdoc />
    public IPresenceSensor Sensor => _scene.Driver;

    /// <summary>No frame ever reaches the driver.</summary>
    public bool RadarIsHeard => false;

    /// <summary>Signals the driver's loops to end.</summary>
    public ValueTask DisposeAsync() => _scene.DisposeAsync();
}
