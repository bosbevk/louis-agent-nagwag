using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Testing.Presence.Rigs;
using Nagwag.Devices.Emulators.Presence;

namespace Nagwag.Devices.Emulators.Tests.Presence.Rigs;

/// <summary>
/// The pretend presence sensor with someone in front of it: the radar sees them three and a half metres off, and the
/// heat sensor feels them.
/// </summary>
public sealed class PretendSomeoneThereRig : IPresenceRig
{
    /// <summary>Sets the pretend sensor to sense someone from the start.</summary>
    public PretendSomeoneThereRig()
    {
        var sensor = new PretendPresenceSensor();
        var someone = new PresenceReading(new RadarReading(true, 3.5), new HeatReading(true));
        sensor.Sense(someone);
        Sensor = sensor;
    }

    /// <inheritdoc />
    public IPresenceSensor Sensor { get; }

    /// <summary>The pretend sensor's radar answers as heard, with the distance it was set to.</summary>
    public bool RadarIsHeard => true;

    /// <summary>The pretend sensor runs nothing, so there is nothing to let go.</summary>
    public ValueTask DisposeAsync() => default;
}
