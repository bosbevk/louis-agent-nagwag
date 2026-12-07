using System.Threading.Channels;
using Nagwag.Devices.Contract.Events;

namespace Nagwag.Devices.Emulators.Events;

/// <summary>
/// The event flow with no siren's board behind it: a test sends each outcome or control, and the camera reads them
/// in the order they were sent, as it will read the board's.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0001-three-standing-rules.md">decision record 0001: every device tool has a pretend twin</seealso>
public sealed class PretendEventFlow : IEventFlow
{
    // One reader, the camera's, and as many inputs as a test sends, none ever dropped.
    private readonly Channel<FlowInput> _inputs =
        Channel.CreateUnbounded<FlowInput>(new UnboundedChannelOptions { SingleReader = true });

    /// <summary>Sends an input to the camera, as the board would; only a test calls it.</summary>
    public void Send(FlowInput input) => _inputs.Writer.TryWrite(input);

    /// <summary>Each input as it comes, until the reader cancels.</summary>
    public IAsyncEnumerable<FlowInput> ReadAllAsync(CancellationToken cancellationToken) =>
        _inputs.Reader.ReadAllAsync(cancellationToken);
}
