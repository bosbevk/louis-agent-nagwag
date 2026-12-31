using System.ComponentModel;

namespace Nagwag.Bench.Cli.Messages;

/// <summary>What the log says of a model on a server the person starts.</summary>
public enum ModelLogMessage
{
    [Description("the model spent its answer on thinking; start it with --reasoning off")]
    SpentOnThinking
}
