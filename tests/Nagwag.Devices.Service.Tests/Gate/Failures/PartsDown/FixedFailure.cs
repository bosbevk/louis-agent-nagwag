using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Messages.Gate;

namespace Nagwag.Devices.Service.Tests.Gate.Failures.PartsDown;

/// <summary>The gate's one fixed failure, as a caller of the device's tools reads it.</summary>
internal static class FixedFailure
{
    /// <summary>The words a caller of this tool reads: the MCP SDK's own, around the gate's fixed message.</summary>
    public static string TextFor(DeviceTool tool) =>
        $"An error occurred invoking '{tool.Wire()}': {MessageText.Template(GateToolMessage.ToolFailed)}";
}
