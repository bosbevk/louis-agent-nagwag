namespace Nagwag.Packs.Watch.Noticing;

/// <summary>Which of the Eye's sensors a notice is about, one or both.</summary>
[Flags]
internal enum NoticingSensors
{
    /// <summary>Neither, which no notice says.</summary>
    None = 0,

    /// <summary>The motion sensor, which notices warmth that moves.</summary>
    MotionSensor = 1,

    /// <summary>The radar, which can go on noticing what stays still.</summary>
    Radar = 2
}
