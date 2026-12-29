using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Spotting;

namespace Nagwag.Bench.Checks.Messages.Spotting;

/// <summary>What the program says while the spotter looks at each photo of a folder.</summary>
public enum SpotterTryText
{
    [Description("{Photo}: {Boxes} boxes, {Milliseconds} ms")]
    [Holes(typeof(PhotoSpottedHoles))]
    Spotted,

    [Description("{Photo}: {Boxes} boxes ({Found}), {Milliseconds} ms")]
    [Holes(typeof(PhotoSpottedHoles))]
    SpottedSome,

    [Description("{Photo}: {Boxes} boxes, and something faint that calls for a look, {Milliseconds} ms")]
    [Holes(typeof(PhotoSpottedHoles))]
    SpottedFaint,

    [Description("{Photo}: {Boxes} boxes ({Found}), and something faint that calls for a look, {Milliseconds} ms")]
    [Holes(typeof(PhotoSpottedHoles))]
    SpottedSomeAndFaint,

    [Description("{Photo}: not looked at, {Milliseconds} ms ({Why})")]
    [Holes(typeof(PhotoNotSpottedHoles))]
    NotSpotted,

    [Description("Private memory after {Photos} photos: {Private} MB, of which .NET's own objects {Managed} MB")]
    [Holes(typeof(MemoryHoles))]
    Memory,

    [Description("Looked at {Looked} of {Photos} photos. Middle {Middle} ms, slowest {Slowest} ms.")]
    [Holes(typeof(SpottedAllHoles))]
    Ends,

    [Description("None of {Photos} photos was looked at.")]
    [Holes(typeof(SpottedAllHoles))]
    EndsWithNone
}
