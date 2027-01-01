using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Testing.Presence.Rigs;
using Nagwag.Devices.Emulators.Presence;

namespace Nagwag.Devices.Emulators.Tests.Presence.Rigs;

/// <summary>The pretend presence sensor as it is made: nobody there, nothing warm, both parts ok.</summary>
public sealed class PretendEmptyRoomRig : IPresenceMovementRig
{
    private readonly PretendPresenceSensor _sensor = new();

    /// <inheritdoc />
    public IPresenceSensor Sensor => _sensor;

    /// <summary>The pretend sensor's radar answers as heard, its health ok.</summary>
    public bool RadarIsHeard => true;

    /// <inheritdoc />
    public Task MoveAsync() => SenseAsync(isWarm: true);

    /// <summary>The pretend sensor takes every no as one that lasted.</summary>
    public Task RestAsync() => SenseAsync(isWarm: false);

    /// <summary>The pretend sensor runs nothing, so there is nothing to let go.</summary>
    public ValueTask DisposeAsync() => default;

    /// <summary>The heat sensor says this from now on, and the radar sees nobody.</summary>
    private Task SenseAsync(bool isWarm)
    {
        _sensor.Sense(new PresenceReading(new RadarReading(false, 0), new HeatReading(isWarm)));
        return Task.CompletedTask;
    }
}
