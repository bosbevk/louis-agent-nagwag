using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Awake.Holes.First;

namespace Nagwag.Bench.Cli.Messages.Awake;

/// <summary>The one short sentence a person reads at first sight, and the words that fill it.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum FirstSightText
{
    [Description("I see {Who} {Where}.")]
    [Holes(typeof(FirstSightHoles))]
    Sees,

    [Description("I think I see {Who} {Where}.")]
    [Holes(typeof(FirstSightHoles))]
    Thinks,

    [Description("a man")]
    Man,

    [Description("a woman")]
    Woman,

    [Description("a child")]
    Child,

    [Description("somebody")]
    Person,

    [Description("{Count} people")]
    [Holes(typeof(ManyHoles))]
    Many,

    [Description("on the left")]
    Left,

    [Description("in the middle")]
    Middle,

    [Description("on the right")]
    Right
}
