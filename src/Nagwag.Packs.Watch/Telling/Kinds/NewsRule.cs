using static Nagwag.Packs.Watch.Telling.Kinds.EyeNews;

namespace Nagwag.Packs.Watch.Telling.Kinds;

/// <summary>Which news shares a count, what gets a line and what the word quiet leaves out.</summary>
public sealed record NewsRule(NewsRule.Subject? About, int Number, bool QuietStops)
{
    /// <summary>The subjects in the order the chat tells them.</summary>
    public enum Subject
    {
        Eye,
        BothLost,
        MotionLost,
        RadarLost,
        Photos,
        Both,
        Motion,
        Radar
    }

    /// <summary>The rule for one kind of news. An opened photo and a change of Eye never join a count.</summary>
    public static NewsRule For(EyeNews kind) => kind switch
    {
        MotionNoticed => new(Subject.Motion, 1, true),
        RadarNoticed => new(Subject.Radar, 1, true),
        BothNoticed => new(Subject.Both, 1, true),
        MotionLost or MotionHeard => new(Subject.MotionLost, 2, true),
        RadarLost or RadarHeard => new(Subject.RadarLost, 2, true),
        CutOffTwice or PhotoMissing or OpenFailed or PhotoRefused or CameraKeepsFailing =>
            new(Subject.Photos, 2, true),
        PhotoOpened => new(null, 2, true),
        EyeLost or EyeHeard => new(Subject.Eye, 5, false),
        BothLost or MotionHeardFirst or RadarHeardFirst or BothHeard => new(Subject.BothLost, 5, false),
        OnlyMotionLost or OnlyMotionHeard => new(Subject.MotionLost, 5, false),
        OnlyRadarLost or OnlyRadarHeard => new(Subject.RadarLost, 5, false),
        AnotherEye => new(null, 5, false),
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };
}
