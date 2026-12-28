namespace Nagwag.Bench.Cli.Starting.Parts;

/// <summary>
/// A part the settings say an Eye has or hasn't, under the name it has there. The camera is none of these, since no
/// Eye without one is planned, and whether it has motors the Eye says itself.
/// </summary>
public enum EyePart
{
    /// <summary>The motion sensor, which notices warmth that moves.</summary>
    MotionSensor,

    /// <summary>The radar, which can go on noticing what stays still.</summary>
    Radar,

    /// <summary>The heat camera, which finds warm places.</summary>
    HeatCamera,

    /// <summary>The speaker, which says words aloud.</summary>
    Speaker
}
