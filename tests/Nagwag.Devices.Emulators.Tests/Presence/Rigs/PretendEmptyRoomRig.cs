using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Testing.Presence.Rigs;
using Nagwag.Devices.Emulators.Presence;

namespace Nagwag.Devices.Emulators.Tests.Presence.Rigs;

/// <summary>The pretend presence sensor as it is made: nobody there, nothing warm, both parts ok.</summary>
public sealed class PretendEmptyRoomRig : IPresenceRig
{
    /// <inheritdoc />
    public IPresenceSensor Sensor { get; } = new PretendPresenceSensor();

    /// <summary>The pretend sensor's radar answers as heard, its health ok.</summary>
    public bool RadarIsHeard => true;

    /// <summary>The pretend sensor runs nothing, so there is nothing to let go.</summary>
    public ValueTask DisposeAsync() => default;
}
