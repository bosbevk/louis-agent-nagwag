using LouisAgent.Choices;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Tests.Tools.Fakes;

/// <summary>
/// Call filters for the tools' own tests, which stand below the gate: each lets every call in under a ticket, for the
/// action its arguments ask, as the gate does for a call its state allows.
/// </summary>
internal static class Admitting
{
    /// <summary>Lets each call in under the ticket of the camera's state at the moment it arrives.</summary>
    public static Action<McpRequestFilters> Now(CameraStates states) =>
        filters => filters.CallToolFilters.Add(next => (call, token) =>
        {
            AdmittedCall.Admit(call, states.Ticket, ActionOf(call));
            return next(call, token);
        });

    /// <summary>Lets each call in under this ticket, whatever the camera's state is by then.</summary>
    public static Action<McpRequestFilters> Under(StateTicket ticket) =>
        filters => filters.CallToolFilters.Add(next => (call, token) =>
        {
            AdmittedCall.Admit(call, ticket, ActionOf(call));
            return next(call, token);
        });

    /// <summary>The action the gate would read from this call, by its tool's exact name and its arguments.</summary>
    private static DeviceAction ActionOf(RequestContext<CallToolRequestParams> call)
    {
        var tool = Enum.GetValues<DeviceTool>().Single(known => known.Wire() == call.Params.Name);
        return ToolActions.TryResolve(tool, call.Params.Arguments, out var action, out var refusal)
            ? action
            : throw new InvalidOperationException(refusal);
    }
}
