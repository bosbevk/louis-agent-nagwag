using Nagwag.Devices.Contract.Presence;

namespace Nagwag.Devices.Emulators.Tests.Presence;

/// <summary>
/// A presence sensor set up on a bench for the contract's tests, whatever it senses. The pretend sensor in a scene a
/// test chose is one rig, and the real driver on the eye's board is another.
/// </summary>
public interface IPresenceRig
{
    /// <summary>The sensor under test, seen only through the contract.</summary>
    IPresenceSensor Sensor { get; }
}
