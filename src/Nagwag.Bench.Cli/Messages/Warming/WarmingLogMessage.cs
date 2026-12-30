using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Warming.Holes;

namespace Nagwag.Bench.Cli.Messages.Warming;

/// <summary>What the log keeps of having the chosen model ready before anybody comes.</summary>
public enum WarmingLogMessage
{
    [Description("The model couldn't be asked to get ready ({Fault}). The chat goes on, and it is asked again later.")]
    [Holes(typeof(WarmingFaultHoles))]
    NotReady,

    [Description("{Model} isn't asked to get ready: nobody priced it, so the request couldn't be counted.")]
    [Holes(typeof(UnpricedModelHoles))]
    NotPriced
}
