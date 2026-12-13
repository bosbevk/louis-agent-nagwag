using System.Linq.Expressions;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Tests.Lights.CaughtCases;

/// <summary>
/// A caught case for the turn's walls, never run: its only uses of the controller's on and of a switch are expression
/// trees, which name each by its token and never call it.
/// </summary>
internal static class TurnInTrees
{
    /// <summary>The controller's on, as a tree.</summary>
    private static Expression<Func<LightsTurn, StateTicket, Task<bool>>> TurnOn() =>
        (turn, ticket) => turn.TryTurnOnAsync(ticket, CancellationToken.None);

    /// <summary>A caller's off, as a tree.</summary>
    private static Expression<Func<LightsTurn, StateTicket, Task>> Switch() =>
        (turn, ticket) => turn.SwitchAsync(LightsRequester.Caller, LightsOutput.Off, ticket, CancellationToken.None);
}
