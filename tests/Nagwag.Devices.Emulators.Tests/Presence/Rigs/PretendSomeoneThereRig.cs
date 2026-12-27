using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Testing.Presence.Rigs;
using Nagwag.Devices.Emulators.Presence;

namespace Nagwag.Devices.Emulators.Tests.Presence.Rigs;

/// <summary>
/// The pretend presence sensor with someone in front of it: the radar sees them three and a half metres off, and the
/// heat sensor feels them. A test can break either one.
/// </summary>
public sealed class PretendSomeoneThereRig : IPresenceFaultRig
{
    private readonly PretendPresenceSensor _sensor = new();

    /// <summary>Sets the pretend sensor to sense someone from the start.</summary>
    public PretendSomeoneThereRig()
    {
        var someone = new PresenceReading(new RadarReading(true, 3.5), new HeatReading(true));
        _sensor.Sense(someone);
    }

    /// <inheritdoc />
    public IPresenceSensor Sensor => _sensor;

    /// <summary>The pretend sensor's radar answers as heard, with the distance it was set to.</summary>
    public bool RadarIsHeard => true;

    /// <summary>The broken sensor answers that it can't be reached from now on.</summary>
    public void Break(DevicePart part) =>
        _sensor.Answer(new PartHealth(part, PartCondition.Unavailable, PartReason.NoResponse));

    /// <summary>The pretend sensor runs nothing, so there is nothing to let go.</summary>
    public ValueTask DisposeAsync() => default;
}
