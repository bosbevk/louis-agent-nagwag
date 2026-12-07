using System.Diagnostics.CodeAnalysis;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.Gate.Holes;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Gate;

/// <summary>
/// Stands in front of every tool call: a call the camera's state allows, with every part it needs ok, goes on to its
/// tool with the ticket of that state; any other is answered as refused, naming why, and no tool runs.
/// </summary>
/// <remarks>
/// A gatekeeper, the one place a call's permission is decided, so no tool asks the state or the register for itself
/// and none can be added that skips them. The state and the ticket are read together, as one ticket, so a change of
/// state can't fall between the check and the ticket the tool carries; a change after it is caught by the tool's
/// take, which refuses a ticket of a state left.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public sealed class ToolGate(CameraStates states, CallPermissions permissions, HealthRegister register)
{
    /// <summary>What stands between two parts named in one refusal.</summary>
    private const string PartSeparator = "; ";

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
        refused = RefusalFor(known, ticket.State);
        if (refused is not null)
            return false;

        AdmittedCall.Admit(call, ticket);
        return true;
    }

    /// <summary>
    /// Why this tool can't run now: its state doesn't allow it, or a part it needs isn't ok. A tool always allowed is
    /// never refused.
    /// </summary>
    private CallToolResult? RefusalFor(DeviceTool tool, OperatingState state)
    {
        if (permissions.AlwaysAllowed.Contains(tool))
            return null;

        if (!permissions.Allows(state, tool))
        {
            var notNow = new StateRefusedHoles(tool.Wire(), state);
            return Refusal(MessageText.Format(GateMessage.StateRefused, notNow));
        }

        // The register alone says whether a need is met; a need it calls unmet names each of its parts, with why.
        var failing = ToolNeeds.For(tool).Select(register.Check).SelectMany(check => check.Failing).ToList();
        if (failing.Count == 0)
            return null;

        var parts = string.Join(PartSeparator, failing.Select(PartInWords));
        var notOk = new PartsNotOkHoles(tool.Wire(), parts);
        return Refusal(MessageText.Format(GateMessage.PartsNotOk, notOk));
    }

    /// <summary>One part that fails a need, how it is and why, as the register holds it.</summary>
    private static string PartInWords(PartHealth health)
    {
        var part = new PartNotOkHoles(health.Part.Wire(), health.Condition.Wire(), health.Reason?.Wire());
        return MessageText.Format(GateMessage.PartNotOk, part);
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
