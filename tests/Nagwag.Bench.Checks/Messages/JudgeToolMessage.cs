using System.ComponentModel;

namespace Nagwag.Bench.Checks.Messages;

/// <summary>What the judge reads in the place of a tool's own words.</summary>
public enum JudgeToolMessage
{
    [Description("No answer came: the turn was cut off while the agent still waited for one.")]
    NoAnswerCame
}
