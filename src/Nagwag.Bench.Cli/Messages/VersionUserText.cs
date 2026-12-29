using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Holes.Versioning;

namespace Nagwag.Bench.Cli.Messages;

/// <summary>What the person reads of which version of the program runs.</summary>
public enum VersionUserText
{
    [Description("Version 0.1.{Number}")]
    [Holes(typeof(VersionNumberHoles))]
    Counted,

    [Description("Version 0.1.{Number} with changes")]
    [Holes(typeof(VersionNumberHoles))]
    CountedWithChanges,

    [Description("Version unknown")]
    Unknown,

    [Description("{Version}, built {Built}")]
    [Holes(typeof(BuiltHoles))]
    Built
}
