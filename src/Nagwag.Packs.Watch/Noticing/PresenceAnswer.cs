namespace Nagwag.Packs.Watch.Noticing;

/// <summary>What one ask of the Eye told about its two sensors: whether each notices something now.</summary>
/// <param name="MotionSensor">The motion sensor's yes or no, or null when there is no reading of it.</param>
/// <param name="Radar">The radar's yes or no, or null when there is no reading of it.</param>
internal sealed record PresenceAnswer(bool? MotionSensor, bool? Radar)
{
    /// <summary>No reading of either: nobody answered in time, or the answer couldn't be read.</summary>
    public static PresenceAnswer Nothing { get; } = new(MotionSensor: null, Radar: null);

    /// <summary>The Eye answered, but lets nobody read its sensors in the state it is in.</summary>
    public static PresenceAnswer Refused { get; } = new(MotionSensor: null, Radar: null) { IsRefused = true };

    /// <summary>Whether the Eye refused. That is no reading either, but it shows that the Eye is there.</summary>
    public bool IsRefused { get; private init; }
}
