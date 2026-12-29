using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Eye.Holes.Counts;
using Nagwag.Bench.Cli.Messages.Eye.Holes.Lines;
using Nagwag.Bench.Cli.Messages.Eye.Holes.Sensors;

namespace Nagwag.Bench.Cli.Messages.Eye;

/// <summary>What the chat says when the Eye or a sensor falls silent, and when it answers again.</summary>
public enum LinkUserText
{
    [Description("motion sensor")] Motion,

    [Description("radar")] Radar,

    [Description("Eye")] Eye,

    [Description("motion sensor or the radar")] EitherSensor,

    [Description("I can't reach the Eye. I'm trying again. Since {At} I may miss something.")]
    [Holes(typeof(AtHoles))]
    EyeLost,

    [Description("The Eye is back.")]
    EyeHeard,

    [Description("""
        {At} I can't hear the {Sensor} since {Since}, so I may miss something. I still hear the {Other}.
        """)]
    [Holes(typeof(SensorLostHoles))]
    SensorLost,

    [Description("{At} I hear the {Sensor} again. I may have missed something since {Since}.")]
    [Holes(typeof(SensorHeardHoles))]
    SensorHeard,

    [Description("{At} I hear the {Sensor} again.")]
    [Holes(typeof(SensorAtHoles))]
    SensorHeardWithoutTimeOfLoss,

    [Description("I can't hear the motion sensor or the radar since {At}, so I notice nothing now.")]
    [Holes(typeof(AtHoles))]
    BothLost,

    [Description("I still can't hear the {Other}.")]
    [Holes(typeof(StillLostHoles))]
    StillLost,

    [Description("I hear the motion sensor and the radar again, so I can notice something again.")]
    BothHeard,

    [Description("I can't hear the {Sensor} since {At}, so I notice nothing now.")]
    [Holes(typeof(SensorAtHoles))]
    OnlySensorLost,

    [Description("I hear the {Sensor} again, so I can notice something again.")]
    [Holes(typeof(SensorHoles))]
    OnlySensorHeard,

    [Description("""
        Another Eye answers now, so I've stopped listening. Start the program again, and it says which Eye you have.
        """)]
    AnotherEye,

    [Description("""
{At} I've stopped listening because of a fault of my own, so I notice nothing more. Close this chat and open it again.
""")]
    [Holes(typeof(AtHoles))]
    ListeningEnded,

    [Description("I lost the Eye at {Since}. Right now I can't hear it, so I may miss something.")]
    [Holes(typeof(SinceHoles))]
    EyeLostOnce,

    [Description("""
        I have lost the Eye {Count} times since {Since}. Right now I can't hear it, so I may miss something.
        """)]
    [Holes(typeof(CountHoles))]
    EyeLostSeveralTimes,

    [Description("I lost the Eye at {Since}. Right now I hear it again, but I may have missed something.")]
    [Holes(typeof(SinceHoles))]
    EyeBackAfterOneLoss,

    [Description("""
        I have lost the Eye {Count} times since {Since}. Right now I hear it again, but I may have missed something.
        """)]
    [Holes(typeof(CountHoles))]
    EyeBackAfterSeveralLosses,

    [Description("I lost both sensors at {Since}. I can't hear them now, so I notice nothing.")]
    [Holes(typeof(SinceHoles))]
    BothLostOnce,

    [Description("I lost both sensors {Count} times since {Since}. I can't hear them now, so I notice nothing.")]
    [Holes(typeof(CountHoles))]
    BothLostSeveralTimes,

    [Description("I lost both sensors at {Since}. After that I heard the {Sensor} again, but not the {Other}.")]
    [Holes(typeof(FirstHeardSinceHoles))]
    OneBackAfterOneLoss,

    [Description("""
        I lost both sensors {Count} times since {Since}. After that I heard the {Sensor} again, but not the {Other}.
        """)]
    [Holes(typeof(FirstHeardCountHoles))]
    OneBackAfterSeveralLosses,

    [Description("I heard the {Sensor} again, but not the {Other}.")]
    [Holes(typeof(FirstHeardHoles))]
    FirstHeard,

    [Description("I lost both sensors at {Since}. I heard both again after that, but I may have missed something.")]
    [Holes(typeof(SinceHoles))]
    BothBackAfterOneLoss,

    [Description("""
        I lost both sensors {Count} times since {Since}. I heard both again after that, but I may have missed something.
        """)]
    [Holes(typeof(CountHoles))]
    BothBackAfterSeveralLosses,

    [Description("I heard both sensors again.")]
    HeardBoth,

    [Description("I lost the {Sensor} at {Since}, and I can't hear it now.")]
    [Holes(typeof(SensorSinceHoles))]
    SensorLostOnce,

    [Description("I lost the {Sensor} {Count} times since {Since}, and I can't hear it now.")]
    [Holes(typeof(SensorCountHoles))]
    SensorLostSeveralTimes,

    [Description("I lost the {Sensor} at {Since}. I heard it again after that, but I may have missed something.")]
    [Holes(typeof(SensorSinceHoles))]
    SensorBackAfterOneLoss,

    [Description("""
        I lost the {Sensor} {Count} times since {Since}. I heard it again after that, but I may have missed something.
        """)]
    [Holes(typeof(SensorCountHoles))]
    SensorBackAfterSeveralLosses,

    [Description("I heard the {Sensor} again.")]
    [Holes(typeof(SensorHoles))]
    HeardSensor
}
