using System.Runtime.CompilerServices;
using Nagwag.Devices.Contract.Events;

namespace Nagwag.Devices.Service.FailingHost;

/// <summary>
/// A board's flow that opens, then fails on its first read with a fault that is no lost connection, so the camera's
/// controller can't carry on and stops the service.
/// </summary>
public sealed class FailingEventFlow : IEventFlow
{
    /// <summary>The words the flow fails with, which a test looks for in what the program wrote as it ended.</summary>
    public const string Failure = "the failing host's board broke on purpose";

    /// <summary>Opens at once.</summary>
    public Task OpenAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>Fails on the first read, unless the read was already called off.</summary>
    public async IAsyncEnumerable<FlowInput> ReadAllAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await Task.Yield();
        if (!cancellationToken.IsCancellationRequested)
            throw new InvalidOperationException(Failure);

        yield break;
    }
}
