namespace Nagwag.Packs.Watch.Telling.Kinds;

/// <summary>What the chat may tell a person without being asked.</summary>
public enum EyeNews
{
    MotionNoticed,
    RadarNoticed,
    BothNoticed,
    EyeLost,
    EyeHeard,
    MotionLost,
    MotionHeard,
    RadarLost,
    RadarHeard,
    BothLost,
    MotionHeardFirst,
    RadarHeardFirst,
    BothHeard,
    OnlyMotionLost,
    OnlyMotionHeard,
    OnlyRadarLost,
    OnlyRadarHeard,
    AnotherEye,
    PhotoOpened,
    CutOffTwice,
    PhotoMissing,
    OpenFailed,
    PhotoRefused,
    CameraKeepsFailing
}
