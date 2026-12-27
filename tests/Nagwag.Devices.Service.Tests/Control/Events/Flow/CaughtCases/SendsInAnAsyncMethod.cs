using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Emulators.Events;

namespace Nagwag.Devices.Service.Tests.Control.Events.Flow.CaughtCases;

/// <summary>A caught case for the sends' wall, never run: its only send is in an async method, past an await.</summary>
internal static class SendsInAnAsyncMethod
{
    /// <summary>A send the compiler puts in the method's state machine.</summary>
    private static async Task SendAsync(PretendEventFlow flow, FlowInput input)
    {
        await Task.Yield();
        flow.Send(input);
    }
}
