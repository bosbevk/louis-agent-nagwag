using Nagwag.Packs.Watch.Telling.Kinds;
using static Nagwag.Packs.Watch.Telling.Kinds.EyeNews;
using static Nagwag.Packs.Watch.Telling.Kinds.NewsRule;

namespace Nagwag.Bench.Cli.Tests.Telling;

/// <summary>The words a person should see for each line and each standing in a message.</summary>
internal static class NewsSentences
{
    internal const string At = "14:02:10 ";
    internal static readonly Dictionary<EyeNews, string> Lines = new()
    {
        [MotionNoticed] = "14:02:06 The motion sensor noticed something.",
        [RadarNoticed] = "14:02:06 The radar noticed something.",
        [BothNoticed] = "14:02:06 The motion sensor and the radar noticed something.",
        [EyeLost] = "I can't reach the Eye. I'm trying again. Since 14:02:06 I may miss something.",
        [EyeHeard] = "The Eye is back.",
        [MotionLost] = "14:02:10 I can't hear the motion sensor since 14:02:06, so I may miss something. " +
                       "I still hear the radar.",
        [RadarLost] = "14:02:10 I can't hear the radar since 14:02:06, so I may miss something. " +
                      "I still hear the motion sensor.",
        [MotionHeard] = "14:02:10 I hear the motion sensor again. I may have missed something since 14:02:00.",
        [RadarHeard] = "14:02:10 I hear the radar again. I may have missed something since 14:02:00.",
        [BothLost] = "I can't hear the motion sensor or the radar since 14:02:06, so I notice nothing now.",
        [MotionHeardFirst] = "I hear the motion sensor again, so I can notice something again.\n" +
                             "I still can't hear the radar.",
        [RadarHeardFirst] = "I hear the radar again, so I can notice something again.\n" +
                            "I still can't hear the motion sensor.",
        [BothHeard] = "I hear the motion sensor and the radar again, so I can notice something again.",
        [OnlyMotionLost] = "I can't hear the motion sensor since 14:02:06, so I notice nothing now.",
        [OnlyRadarLost] = "I can't hear the radar since 14:02:06, so I notice nothing now.",
        [OnlyMotionHeard] = "I hear the motion sensor again, so I can notice something again.",
        [OnlyRadarHeard] = "I hear the radar again, so I can notice something again.",
        [AnotherEye] = "Another Eye answers now, so I've stopped listening. " +
                       "Start the program again, and it says which Eye you have.",
        [PhotoOpened] = "14:02:06 Used for 14:02:00: the camera, 1 photo, opened.",
        [CutOffTwice] = "14:02:00 No photo: it was cut off twice, because the Eye changed its state.",
        [PhotoMissing] = "14:02:00 No photo: the camera was asked, but no photo arrived from the Eye.",
        [OpenFailed] = "14:02:00 No photo: the camera took one, but it couldn't be opened here.",
        [PhotoRefused] = "14:02:00 No photo: the camera was asked, and the Eye said no.",
        [ListeningEnded] = "14:02:06 I've stopped listening because of a fault of my own, so I notice nothing more. " +
                           "Close this chat and open it again."
    };

    internal static readonly (EyeNews Kind, bool EyeHeard, string Text)[] AtListen =
    [
        (MotionLost, false, "I can't hear the motion sensor since 14:02:06, so I notice nothing now."),
        (RadarLost, false, "I can't hear the radar since 14:02:06, so I notice nothing now."),
        (MotionHeard, false, "I heard the motion sensor again."),
        (RadarHeard, false, "I heard the radar again."),
        (MotionHeard, true, "14:02:10 I hear the motion sensor again."),
        (RadarHeard, true, "14:02:10 I hear the radar again.")
    ];

    internal static readonly Subject[] NeverEmpty = [Subject.Photos, Subject.Motion, Subject.Radar, Subject.Both];

    internal static readonly (Subject About, EyeNews[] States, string One, string Three, string? None)[] Entries =
    [
        (Subject.Eye, [EyeLost],
            "I lost the Eye at 14:02:06. Right now I can't hear it, so I may miss something.",
            "I have lost the Eye 3 times since 14:02:06. Right now I can't hear it, so I may miss something.",
            "I still can't hear the Eye."),
        (Subject.Eye, [EyeHeard],
            "I lost the Eye at 14:02:06. Right now I hear it again, but I may have missed something.",
            "I have lost the Eye 3 times since 14:02:06. Right now I hear it again, but I may have missed something.",
            "The Eye is back."),
        (Subject.BothLost, [BothLost],
            "I lost both sensors at 14:02:06. I can't hear them now, so I notice nothing.",
            "I lost both sensors 3 times since 14:02:06. I can't hear them now, so I notice nothing.",
            "I still can't hear the motion sensor or the radar."),
        (Subject.BothLost, [MotionHeardFirst],
            "I lost both sensors at 14:02:06. After that I heard the motion sensor again, but not the radar.",
            "I lost both sensors 3 times since 14:02:06. After that I heard the motion sensor again, " +
            "but not the radar.",
            "I heard the motion sensor again, but not the radar."),
        (Subject.BothLost, [RadarHeardFirst],
            "I lost both sensors at 14:02:06. After that I heard the radar again, but not the motion sensor.",
            "I lost both sensors 3 times since 14:02:06. After that I heard the radar again, " +
            "but not the motion sensor.",
            "I heard the radar again, but not the motion sensor."),
        (Subject.BothLost, [BothHeard],
            "I lost both sensors at 14:02:06. I heard both again after that, but I may have missed something.",
            "I lost both sensors 3 times since 14:02:06. I heard both again after that, " +
            "but I may have missed something.",
            "I heard both sensors again."),
        (Subject.MotionLost, [MotionLost, OnlyMotionLost],
            "I lost the motion sensor at 14:02:06, and I can't hear it now.",
            "I lost the motion sensor 3 times since 14:02:06, and I can't hear it now.",
            "I still can't hear the motion sensor."),
        (Subject.MotionLost, [MotionHeard, OnlyMotionHeard],
            "I lost the motion sensor at 14:02:06. I heard it again after that, but I may have missed something.",
            "I lost the motion sensor 3 times since 14:02:06. I heard it again after that, " +
            "but I may have missed something.",
            "I heard the motion sensor again."),
        (Subject.RadarLost, [RadarLost, OnlyRadarLost],
            "I lost the radar at 14:02:06, and I can't hear it now.",
            "I lost the radar 3 times since 14:02:06, and I can't hear it now.",
            "I still can't hear the radar."),
        (Subject.RadarLost, [RadarHeard, OnlyRadarHeard],
            "I lost the radar at 14:02:06. I heard it again after that, but I may have missed something.",
            "I lost the radar 3 times since 14:02:06. I heard it again after that, but I may have missed something.",
            "I heard the radar again."),
        (Subject.Photos, [CutOffTwice, PhotoMissing, OpenFailed, PhotoRefused],
            "Photos that didn't open since 14:02:06: 1.", "Photos that didn't open since 14:02:06: 3.", null),
        (Subject.Both, [BothNoticed],
            "The motion sensor and the radar noticed something at 14:02:06.",
            "The motion sensor and the radar noticed something 3 times since 14:02:06.", null),
        (Subject.Motion, [MotionNoticed],
            "The motion sensor noticed something at 14:02:06.",
            "The motion sensor noticed something 3 times since 14:02:06.", null),
        (Subject.Radar, [RadarNoticed],
            "The radar noticed something at 14:02:06.",
            "The radar noticed something 3 times since 14:02:06.", null)
    ];
}
