using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Holes.ModelView;

namespace Nagwag.Bench.Cli.Messages;

/// <summary>What the log says of a model on a server the person starts.</summary>
public enum ModelLogMessage
{
    [Description("the model spent its answer on thinking; start it with --reasoning off")]
    SpentOnThinking,

    [Description("a call of {Tool} broke down with {Fault}, and the person read none of it")]
    [Holes(typeof(BrokenCallHoles))]
    CallBroke,

    [Description("an answer said how it is at the Eye now with nothing read for it, so it was held back")]
    NothingReadYet
}
