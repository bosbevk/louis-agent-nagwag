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

    [Description("an answer said what no tool had told it, so it was held back and the tool was called")]
    NothingReadYet,

    [Description("the chat got no answer from the AI ({Faults}), and the person was told plainly")]
    [Holes(typeof(NoAnswerHoles))]
    NoAnswer,

    [Description("the AI's provider turned the chat's request down, and said why: {Reason}")]
    [Holes(typeof(RefusedHoles))]
    Refused
}
