using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Emulators.Presence;

namespace Nagwag.Devices.Emulators.Tests.Presence;

/// <summary>The pretend presence sensor as it is made: nobody there, nothing warm, both parts ok.</summary>
public sealed class PretendEmptyRoomRig : IPresenceRig
{
    /// <inheritdoc />
    public IPresenceSensor Sensor { get; } = new PretendPresenceSensor();
}
