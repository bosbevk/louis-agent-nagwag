using System.Diagnostics.CodeAnalysis;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.Gate.Holes;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Gate;

/// <summary>
/// Stands in front of every tool call: a call the camera's state allows goes on to its tool with the ticket of that
/// state; any other is answered as refused, naming why, and no tool runs.
/// </summary>
/// <remarks>
/// A gatekeeper, the one place a call's permission is decided, so no tool asks the state for itself and none can be
/// added that skips it. The state and the ticket are read together, as one ticket, so a change of state can't fall
/// between the check and the ticket the tool carries; a change after it is caught by the tool's take, which refuses
/// a ticket of a state left.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public sealed class ToolGate(CameraStates states, CallPermissions permissions)
{
    /// <summary>The call filter the service's MCP server runs every tool call through.</summary>
    public McpRequestHandler<CallToolRequestParams, CallToolResult> Guard(
        McpRequestHandler<CallToolRequestParams, CallToolResult> next) =>
        (call, cancellationToken) => TryAdmit(call, out var refused)
            ? next(call, cancellationToken)
            : ValueTask.FromResult(refused);

    /// <summary>Lets the call in under the ticket of the state now, or answers why not.</summary>
    private bool TryAdmit(
        RequestContext<CallToolRequestParams> call, [NotNullWhen(false)] out CallToolResult? refused)
    {
        // A name that isn't one of the device's tools is refused here, so no tool is reached without the table.
        var name = call.Params.Name;
        if (!SettingChoice.TryParse<DeviceTool>(name, out var tool) || tool is not { } known)
        {
            var notATool = new NotAToolHoles(name);
            refused = Refusal(MessageText.Format(GateMessage.NotATool, notATool));
            return false;
        }

        var ticket = states.Ticket;
        if (!permissions.Allows(ticket.State, known))
        {
            var notNow = new StateRefusedHoles(known.Wire(), ticket.State);
            refused = Refusal(MessageText.Format(GateMessage.StateRefused, notNow));
            return false;
        }

        AdmittedCall.Admit(call, ticket);
        refused = null;
        return true;
    }

    /// <summary>A refusal the caller reads as the tool's error.</summary>
    private static CallToolResult Refusal(string text)
    {
        var reason = new TextContentBlock { Text = text };
        return new CallToolResult
        {
            IsError = true,
            Content = [reason]
        };
    }
}
