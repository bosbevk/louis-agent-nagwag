using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Emulators.Events;

namespace Nagwag.Devices.Service.Tests.Control.Events.Flow.CaughtCases;

/// <summary>A caught case for the sends' wall, never run: its only send is inside a lambda.</summary>
internal static class SendsInALambda
{
    /// <summary>A send the compiler puts in a type of its own.</summary>
    private static Action<PretendEventFlow, FlowInput> Sends() => (flow, input) => flow.Send(input);
}
