namespace Nagwag.Bench.Testing.Chat.Offering;

/// <summary>The exact tools the chat's AI is offered, in the one place a new tool is added to.</summary>
public static class OfferedTools
{
    /// <summary>Those of the chat itself, and the one read of the Eye's that every Eye has.</summary>
    public static IReadOnlyList<string> OfAFixedEye { get; } =
    [
        "GetToday", "ShowPhoto", "DescribeView", "ReadEyeHealth", "FindEvents", "ReadEvent", "ShowKeptPhotos",
        "eye_motion_get_presence"
    ];

    /// <summary>All of them, for an Eye with every part.</summary>
    public static IReadOnlyList<string> All { get; } =
    [
        .. OfAFixedEye, "eye_thermal_get_hotspots", "eye_camera_capture_frame", "eye_camera_set_pan",
        "eye_camera_set_tilt", "eye_audio_speak"
    ];
}
