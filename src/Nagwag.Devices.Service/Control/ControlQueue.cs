using System.Threading.Channels;

namespace Nagwag.Devices.Service.Control;

/// <summary>
/// The one queue into the camera's controller: the event flow, the sensors, the health register and the clock only
/// write into it, and the controller alone reads it, in the order things came.
/// </summary>
/// <seealso href="https://learn.microsoft.com/dotnet/core/extensions/channels">Microsoft Learn: System.Threading.Channels</seealso>
public sealed class ControlQueue
{
    private readonly Channel<ControlInput> _channel =
        Channel.CreateUnbounded<ControlInput>(new UnboundedChannelOptions { SingleReader = true });

    /// <summary>
    /// Puts an input at the back of the queue, at once, from any thread. The queue has no bound and is never closed, so
    /// a write is never refused.
    /// </summary>
    public void Write(ControlInput input) => _channel.Writer.TryWrite(input);

    /// <summary>Each input in turn, as it comes, until the reader stops.</summary>
    public IAsyncEnumerable<ControlInput> ReadAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}
