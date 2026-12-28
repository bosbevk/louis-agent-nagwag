using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.HearingLog.Holes;

namespace Nagwag.Packs.Watch.Messages.HearingLog;

/// <summary>What the log keeps when whoever hears the Eye's notices beside the log couldn't take one.</summary>
public enum HearingLogMessage
{
    [Description("Something the Eye noticed was lost to the chat's lines by a fault of ours ({Fault}).")]
    [Holes(typeof(HearingFaultHoles))]
    Lost
}
