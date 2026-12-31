using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Warming.Holes;

namespace Nagwag.Bench.Cli.Messages.Warming;

/// <summary>What the log keeps of having the chosen model ready before anybody comes.</summary>
public enum WarmingLogMessage
{
    [Description("The model couldn't be asked to get ready ({Fault}). The chat goes on, and it is asked again later.")]
    [Holes(typeof(WarmingFaultHoles))]
    NotReady
}
