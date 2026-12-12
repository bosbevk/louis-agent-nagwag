using System.Diagnostics.CodeAnalysis;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.Gate.Holes;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Gate;

/// <summary>
/// Carries the ticket the gate admitted a tool call under, and the action it admitted it for, from the gate to the
/// tool, in the call's own request context. The SDK shares that context's items between a request's filters and its
/// handler, so both go with this one call and no other. A call with nothing, or anything else, under a key has none.
/// </summary>
public static class AdmittedCall
{
    // Named for this service, so no filter or handler of the SDK's or anyone else's uses the same keys.
    private const string TicketKey = "Nagwag.Devices.Service.Gate.AdmittedCall.Ticket";
    private const string ActionKey = "Nagwag.Devices.Service.Gate.AdmittedCall.Action";
    private const string BegunKey = "Nagwag.Devices.Service.Gate.AdmittedCall.Begun";

    /// <summary>Gives this call the ticket it was admitted under, and the action it was admitted for.</summary>
    public static void Admit(RequestContext<CallToolRequestParams> call, StateTicket ticket, DeviceAction action)
    {
        call.Items[TicketKey] = ticket;
        call.Items[ActionKey] = action;
    }

    /// <summary>The ticket this call was admitted under, or none when the gate gave it none.</summary>
    public static StateTicket? TicketOf(RequestContext<CallToolRequestParams> call) =>
        call.Items.TryGetValue(TicketKey, out var held) ? held as StateTicket : null;

    /// <summary>The action this call was admitted for, or none when the gate gave it none.</summary>
    public static DeviceAction? ActionOf(RequestContext<CallToolRequestParams> call) =>
        call.Items.TryGetValue(ActionKey, out var held) ? held as DeviceAction? : null;

    /// <summary>
    /// Whether the call's tool began: its handler was entered, past the SDK's reading of its arguments. A failure
    /// before that is the call's, and one after it the device's.
    /// </summary>
    public static bool HasBegun(RequestContext<CallToolRequestParams> call) => call.Items.ContainsKey(BegunKey);

    /// <summary>
    /// Marks the tool as begun, then finds the ticket this call of the tool was admitted under, or says that no gate
    /// let it in, so the tool runs nothing. Every tool calls it first.
    /// </summary>
    public static bool TryFindTicket(
        RequestContext<CallToolRequestParams> call,
        DeviceTool tool,
        [NotNullWhen(true)] out StateTicket? ticket,
        [NotNullWhen(false)] out string? refusal)
    {
        // Marked before the ticket is looked for, so a call that reached its tool with no ticket still began there,
        // and its failure is never taken for the caller's arguments.
        call.Items[BegunKey] = true;

        ticket = TicketOf(call);
        if (ticket is not null)
        {
            refusal = null;
            return true;
        }

        var notAdmitted = new NotAdmittedHoles(tool.Wire());
        refusal = MessageText.Format(GateToolMessage.NotAdmitted, notAdmitted);
        return false;
    }
}
