using Nagwag.Devices.Contract.Presence;

namespace Nagwag.Devices.Contract.Testing.Presence.Rigs;

/// <summary>
/// A presence sensor set up on a bench for the contract's tests: the pretend sensor in a scene a test chose, the real
/// driver over pretend lines and a pretend radar, or the real sensors in a scene a person set up. Each test lets its
/// rig go, so a driver's loops end.
/// </summary>
public interface IPresenceRig : IAsyncDisposable
{
    /// <summary>The sensor under test, seen only through the contract.</summary>
    IPresenceSensor Sensor { get; }

    /// <summary>Whether the radar's frames reach the sensor here, so a sighting carries what they measured.</summary>
    bool RadarIsHeard { get; }
}
