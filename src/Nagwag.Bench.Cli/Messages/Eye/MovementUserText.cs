using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Eye.Holes.Counts;
using Nagwag.Bench.Cli.Messages.Eye.Holes.Lines;
using Nagwag.Bench.Cli.Messages.Eye.Holes.Spans;

namespace Nagwag.Bench.Cli.Messages.Eye;

/// <summary>What the chat says of a movement and the photo it asked for.</summary>
public enum MovementUserText
{
    [Description("{At} The {Sensor} noticed something.")]
    [Holes(typeof(SensorAtHoles))]
    Noticed,

    [Description("{At} The motion sensor and the radar noticed something.")]
    [Holes(typeof(AtHoles))]
    BothNoticed,

    [Description("{At} The {Sensor} notices it too.")]
    [Holes(typeof(SensorAtHoles))]
    AlsoNoticed,

    [Description("{OpenedAt} Used for {At}: the camera, 1 photo, opened.")]
    [Holes(typeof(PhotoOpenedHoles))]
    PhotoOpened,

    [Description("{At} No photo: it was cut off twice, because the Eye changed its state.")]
    [Holes(typeof(AtHoles))]
    CutOffTwice,

    [Description("{At} No photo: the camera was asked, but no photo arrived from the Eye.")]
    [Holes(typeof(AtHoles))]
    PhotoMissing,

    [Description("{At} No photo: the camera took one, but it couldn't be opened here.")]
    [Holes(typeof(AtHoles))]
    OpenFailed,

    [Description("{At} No photo: the camera was asked, and the Eye said no.")]
    [Holes(typeof(AtHoles))]
    PhotoRefused,

    [Description("{At} {Sentences}")]
    [Holes(typeof(GatheredHoles))]
    Gathered,

    [Description("Photos that didn't open since {Since}: {Count}.")]
    [Holes(typeof(CountHoles))]
    Photos,

    [Description("The motion sensor and the radar noticed something at {Since}.")]
    [Holes(typeof(SinceHoles))]
    BothOnce,

    [Description("The motion sensor and the radar noticed something {Count} times since {Since}.")]
    [Holes(typeof(CountHoles))]
    BothSeveralTimes,

    [Description("The {Sensor} noticed something at {Since}.")]
    [Holes(typeof(SensorSinceHoles))]
    Once,

    [Description("The {Sensor} noticed something {Count} times since {Since}.")]
    [Holes(typeof(SensorCountHoles))]
    SeveralTimes,

    [Description("{Since} to {Until} The motion sensor and the radar noticed something, {Count} times.")]
    [Holes(typeof(CountSpanHoles))]
    BothOverSpan,

    [Description("{Since} to {Until} The {Sensor} noticed something, {Count} times.")]
    [Holes(typeof(SensorSpanHoles))]
    OverSpan,

    [Description("The motion sensor and the radar noticed something {Count} times from {Since} to {Until}.")]
    [Holes(typeof(CountSpanHoles))]
    BothSeveralTimesUntil,

    [Description("The {Sensor} noticed something {Count} times from {Since} to {Until}.")]
    [Holes(typeof(SensorSpanHoles))]
    SeveralTimesUntil
}
