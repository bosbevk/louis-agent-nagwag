namespace Nagwag.Packs.Watch.Noticing;

/// <summary>Which of the Eye's sensors are meant, one or both: those a notice is about, or those listened to.</summary>
[Flags]
public enum NoticingSensors
{
    /// <summary>Neither, which no notice says.</summary>
    None = 0,

    /// <summary>The motion sensor, which notices warmth that moves.</summary>
    MotionSensor = 1,

    /// <summary>The radar, which can go on noticing what stays still.</summary>
    Radar = 2
}
