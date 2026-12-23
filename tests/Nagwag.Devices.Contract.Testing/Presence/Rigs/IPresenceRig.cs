using Nagwag.Devices.Contract.Presence;

namespace Nagwag.Devices.Contract.Testing.Presence.Rigs;

/// <summary>
/// A presence sensor set up on a bench for the contract's tests, whatever it senses: the pretend sensor in a scene a
/// test chose, or the real driver over the pretend lines and radar. Each test lets its rig go, so a driver's loops end.
/// </summary>
public interface IPresenceRig : IAsyncDisposable
{
    /// <summary>The sensor under test, seen only through the contract.</summary>
    IPresenceSensor Sensor { get; }

    /// <summary>Whether the radar's frames reach the sensor here, so a sighting carries what they measured.</summary>
    bool RadarIsHeard { get; }
}
