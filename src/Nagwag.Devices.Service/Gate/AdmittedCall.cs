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
/// Carries the ticket the gate admitted a tool call under, from the gate to the tool, in the call's own request
/// context. The SDK shares that context's items between a request's filters and its handler, so the ticket goes with
/// this one call and no other. A call with no ticket, or anything else under its key, has none.
/// </summary>
public static class AdmittedCall
{
    // Named for this service, so no filter or handler of the SDK's or anyone else's uses the same key.
    private const string TicketKey = "Nagwag.Devices.Service.Gate.AdmittedCall.Ticket";

    /// <summary>Gives this call the ticket it was admitted under.</summary>
    public static void Admit(RequestContext<CallToolRequestParams> call, StateTicket ticket) =>
        call.Items[TicketKey] = ticket;

    /// <summary>The ticket this call was admitted under, or none when the gate gave it none.</summary>
    public static StateTicket? TicketOf(RequestContext<CallToolRequestParams> call) =>
        call.Items.TryGetValue(TicketKey, out var held) ? held as StateTicket : null;

    /// <summary>
    /// Finds the ticket this call of the tool was admitted under, or says that no gate let it in, so the tool runs
    /// nothing.
    /// </summary>
    public static bool TryFindTicket(
        RequestContext<CallToolRequestParams> call,
        DeviceTool tool,
        [NotNullWhen(true)] out StateTicket? ticket,
        [NotNullWhen(false)] out string? refusal)
    {
        ticket = TicketOf(call);
        if (ticket is not null)
        {
            refusal = null;
            return true;
        }

        var notAdmitted = new NotAdmittedHoles(tool.Wire());
        refusal = MessageText.Format(GateMessage.NotAdmitted, notAdmitted);
        return false;
    }
}
