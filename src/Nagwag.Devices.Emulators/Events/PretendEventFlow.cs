using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Events.Failures;

namespace Nagwag.Devices.Emulators.Events;

/// <summary>
/// The event flow with no siren's board behind it: a test sends each outcome or control, and the camera reads them
/// in the order they were sent, once it has opened the flow, as it will read the board's. A test can drop the
/// connection or hold it down, and what it sends meanwhile waits for the next open.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0001-three-standing-rules.md">decision record 0001: every device tool has a pretend twin</seealso>
public sealed class PretendEventFlow : IEventFlow
{
    private readonly Lock _gate = new();

    // One reader, the camera's, and as many inputs as a test sends, none ever dropped, whether the flow is open or not.
    private readonly Channel<FlowInput> _inputs =
        Channel.CreateUnbounded<FlowInput>(new UnboundedChannelOptions { SingleReader = true });

    // The connection a reader holds now, none before the first open or after a drop.
    private CancellationTokenSource? _connection;
    private bool _heldDown;
    private int _attempts;

    /// <summary>How many times a reader has tried to open the flow, held down or not.</summary>
    public int Attempts => Volatile.Read(ref _attempts);

    /// <summary>Sends an input to the camera, as the board would; only a test calls it.</summary>
    public void Send(FlowInput input) => _inputs.Writer.TryWrite(input);

    /// <summary>
    /// Cuts the connection a reader holds, as a broker gone away would: its read ends as lost, and it must open the
    /// flow again.
    /// </summary>
    public void Drop()
    {
        CancellationTokenSource? cut;
        lock (_gate)
        {
            cut = _connection;
            _connection = null;
        }

        cut?.Cancel();
    }

    /// <summary>Keeps every open from now on from connecting, until the flow is restored.</summary>
    public void HoldDown()
    {
        lock (_gate)
            _heldDown = true;
    }

    /// <summary>Lets an open connect again.</summary>
    public void Restore()
    {
        lock (_gate)
            _heldDown = false;
    }

    /// <summary>Connects at once, or is lost while the flow is held down.</summary>
    public Task OpenAsync(CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _attempts);
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled(cancellationToken);

        lock (_gate)
        {
            if (_heldDown)
                return Task.FromException(new FlowLostException());

            _connection = new CancellationTokenSource();
            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// Each input as it comes, until the reader cancels or the connection is dropped; a read before the flow is open
    /// is refused.
    /// </summary>
    public async IAsyncEnumerable<FlowInput> ReadAllAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var connection = ReadConnection();
        using var reading = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, connection);
        while (true)
            yield return await NextAsync(reading.Token, cancellationToken);
    }

    /// <summary>The connection a reader holds now; there is none to read before the flow is open.</summary>
    private CancellationToken ReadConnection()
    {
        lock (_gate)
            return _connection?.Token ?? throw new InvalidOperationException();
    }

    /// <summary>
    /// The next input. A read the connection's drop cut off is lost, while one the reader cancelled is the reader's;
    /// either way the input it waited for stays queued.
    /// </summary>
    private async Task<FlowInput> NextAsync(CancellationToken reading, CancellationToken caller)
    {
        try
        {
            return await _inputs.Reader.ReadAsync(reading);
        }
        catch (OperationCanceledException failure) when (!caller.IsCancellationRequested)
        {
            throw new FlowLostException(failure);
        }
    }
}
