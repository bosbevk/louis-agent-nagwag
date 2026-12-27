using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Contract.Presence;

/// <summary>
/// The radar and the heat sensor that say whether someone is there: the pretend pair, and later the real ones'
/// drivers. Each is read as its own reading, never folded into one verdict, and each answers its own health.
/// </summary>
public interface IPresenceSensor : IReportsHealth
{
    /// <summary>The parts a presence sensor answers for, the radar and the heat sensor, in that order.</summary>
    static IReadOnlyList<DevicePart> Parts { get; } = [DevicePart.Radar, DevicePart.HeatSensor];

    /// <summary>
    /// How far its radar can sense at all, in metres, as its maker declares it: no setting may ask it to judge further
    /// than this. It is a maximum, never a promise that every target is seen that far.
    /// </summary>
    double RadarReachMetres { get; }

    /// <summary>
    /// Reads both sensors as they are now. A sensor's fault is thrown at most once, as it begins, and after that
    /// both still answer, so one that is down doesn't cost the other's reading.
    /// </summary>
    Task<PresenceReading> ReadAsync(CancellationToken cancellationToken);
}
