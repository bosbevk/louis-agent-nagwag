using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Tests.Tools.Fakes;

/// <summary>
/// Call filters for the tools' own tests, which stand below the gate: each lets every call in under a ticket, as the
/// gate does for a call its state allows.
/// </summary>
internal static class Admitting
{
    /// <summary>Lets each call in under the ticket of the camera's state at the moment it arrives.</summary>
    public static Action<McpRequestFilters> Now(CameraStates states) =>
        filters => filters.CallToolFilters.Add(next => (call, token) =>
        {
            AdmittedCall.Admit(call, states.Ticket);
            return next(call, token);
        });

    /// <summary>Lets each call in under this ticket, whatever the camera's state is by then.</summary>
    public static Action<McpRequestFilters> Under(StateTicket ticket) =>
        filters => filters.CallToolFilters.Add(next => (call, token) =>
        {
            AdmittedCall.Admit(call, ticket);
            return next(call, token);
        });
}
