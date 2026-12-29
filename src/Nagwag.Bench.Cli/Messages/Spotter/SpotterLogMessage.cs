using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Holes.Spotter;

namespace Nagwag.Bench.Cli.Messages.Spotter;

/// <summary>What the log keeps of the spotter's start.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum SpotterLogMessage
{
    [Description("The spotter was switched on and isn't there. Its folder in the settings: \"{Folder}\", where blank " +
                 "is the program's own. {Failure}")]
    [Holes(typeof(SpotterNotMadeHoles))]
    NotMade
}
