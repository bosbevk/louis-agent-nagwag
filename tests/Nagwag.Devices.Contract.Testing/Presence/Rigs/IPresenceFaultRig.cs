using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Contract.Testing.Presence.Rigs;

/// <summary>
/// A presence rig with someone in front of both sensors that can break one of them for good, so the contract can see
/// what that costs the other. A rig that can't, such as the real sensors on the bench, is only an
/// <see cref="IPresenceRig"/>.
/// </summary>
public interface IPresenceFaultRig : IPresenceRig
{
    /// <summary>Breaks the radar or the heat sensor for good, from now on.</summary>
    void Break(DevicePart part);
}
