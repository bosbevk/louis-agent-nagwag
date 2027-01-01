using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Eye.Holes.Lines;
using Nagwag.Bench.Cli.Messages.Keeping.Holes;

namespace Nagwag.Bench.Cli.Messages.Keeping;

/// <summary>What the person reads about the photos kept on their disk.</summary>
public enum KeepingUserText
{
    [Description("""
Photos I look at while I watch, and photos you ask for, are kept in {Folder}, for {Days} and up to {Gigabytes} GB.
""")]
    [Holes(typeof(KeptInHoles))]
    KeptIn,

    [Description("""
I go on, but I can't keep every photo in {Folder}. The disk may be full or slow, or I may not write there.
""")]
    [Holes(typeof(NotKeptHoles))]
    NotKept,

    [Description("{At}. The {Sensor} noticed something. Nothing was written in the chat.")]
    [Holes(typeof(SensorAtHoles))]
    OnlyNoticed,

    [Description("{At}. The motion sensor and the radar noticed something. Nothing was written in the chat.")]
    [Holes(typeof(AtHoles))]
    OnlyBothNoticed
}
