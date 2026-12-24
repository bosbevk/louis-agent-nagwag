using System.Runtime.CompilerServices;
using Nagwag.Devices.Contract.Events;

namespace Nagwag.Devices.Service.Tests.Gate.Fakes;

/// <summary>
/// An event flow that isn't the pretend one: it opens at once, stays open and has nothing to say, so a camera on it
/// goes on watching.
/// </summary>
internal sealed class OpenFlow : IEventFlow
{
    /// <inheritdoc />
    public Task OpenAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>No input ever comes, until the reader cancels.</summary>
    public async IAsyncEnumerable<FlowInput> ReadAllAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        yield break;
    }
}
