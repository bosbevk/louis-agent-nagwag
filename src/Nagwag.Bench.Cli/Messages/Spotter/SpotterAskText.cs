using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Holes.Spotter;

namespace Nagwag.Bench.Cli.Messages.Spotter;

/// <summary>What the spotter is asked, which is all that a turn of its holds.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum SpotterAskText
{
    [Description("photo {Number}")]
    [Holes(typeof(PhotoAskedHoles))]
    PhotoAsked
}
