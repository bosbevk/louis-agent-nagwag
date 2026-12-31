using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Keeping.Holes.Losing;

namespace Nagwag.Bench.Cli.Messages.Keeping;

/// <summary>What the person is told of photos of the watch that were lost.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum LossUserText
{
    [Description("1 photo was lost: {Why}.")]
    [Holes(typeof(OneLostHoles))]
    OneLost,

    [Description("{Photos} photos were lost: {Why}.")]
    [Holes(typeof(ManyLostHoles))]
    ManyLost,

    [Description("Photos may be missing: {Why}.")]
    [Holes(typeof(OneLostHoles))]
    MayBeMissing,

    [Description("the network was away for {Seconds} seconds")]
    [Holes(typeof(AwayHoles))]
    NetworkAwayFor,

    [Description("the network was away for a second")]
    NetworkAwayShortly,

    [Description("the network was away")] NetworkAway,

    [Description("the Eye's memory was full")]
    EyeFull,

    [Description("the Eye couldn't keep up")]
    EyeSlow,

    [Description("they were too large for the Eye's memory")]
    TooLarge,

    [Description("the camera gave none")] Camera,

    [Description("the camera was too warm")]
    TooWarm,

    [Description("what came wasn't a whole photo")]
    Damaged,

    [Description("the disk was full")] DiskFull,

    [Description("the disk couldn't be written to")]
    DiskFailed,

    [Description("the disk was too slow")] DiskSlow,

    [Description("the Eye started again at {At}")]
    [Holes(typeof(StartedAgainHoles))]
    EyeRestarted,

    [Description("the reason isn't known")]
    Unknown
}
