using Nagwag.Devices.Drivers.Presence.Hardware;

namespace Nagwag.Devices.Emulators.Presence;

/// <summary>
/// One link to the pretend radar: a read gives the bytes a test sent, one send at a time, then waits for the next,
/// and after them the failure or the close a test asked for. Disposing it fails a read still waiting, as the real
/// serial port does when it closes.
/// </summary>
/// <remarks>
/// Fowler's fake, at the presence driver's serial port: the reader that will run on the farm reads it unchanged, so
/// a link that splits frames, fails, closes or ignores its token is proved before any radar is wired.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0001-three-standing-rules.md">decision record 0001: every device tool has a pretend twin, built first</seealso>
public sealed class PretendRadarConnection : IRadarConnection
{
    private readonly Lock _gate = new();
    private readonly List<ReadOnlyMemory<byte>> _sent = [];
    private readonly TaskCompletionSource _waiting = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private TaskCompletionSource _change = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private bool _fails;
    private bool _closed;
    private bool _ignoresCancellation;
    private bool _disposed;

    /// <summary>Done once a read has had to wait, with nothing sent for it.</summary>
    public Task Waiting => _waiting.Task;

    /// <summary>Whether the link has been closed by whoever owns it.</summary>
    public bool IsDisposed
    {
        get
        {
            lock (_gate)
                return _disposed;
        }
    }

    /// <summary>Sends these bytes, which one read takes, or more than one when its buffer is smaller.</summary>
    public void Send(byte[] bytes)
    {
        lock (_gate)
        {
            _sent.Add(bytes);
            Signal();
        }
    }

    /// <summary>Makes every read after the bytes already sent fail, as a link that broke.</summary>
    public void FailRead()
    {
        lock (_gate)
        {
            _fails = true;
            Signal();
        }
    }

    /// <summary>Closes the far end after the bytes already sent, so a read after them gives none.</summary>
    public void Close()
    {
        lock (_gate)
        {
            _closed = true;
            Signal();
        }
    }

    /// <summary>From now on a waiting read ignores its token, and only closing the link ends it.</summary>
    public void IgnoreCancellation()
    {
        lock (_gate)
            _ignoresCancellation = true;
    }

    /// <inheritdoc />
    public async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken)
    {
        while (true)
        {
            if (TryTake(buffer, out var change, out var ignoresCancellation) is { } count)
                return count;

            await (ignoresCancellation ? change : change.WaitAsync(cancellationToken));
        }
    }

    /// <summary>Closes the link, failing a read still waiting; a second close does nothing more.</summary>
    public ValueTask DisposeAsync()
    {
        lock (_gate)
        {
            _disposed = true;
            Signal();
        }

        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// Gives a read what it can have now: the next bytes sent, a failure, or none at the far end's close; or nothing
    /// yet, with the change to wait for.
    /// </summary>
    private int? TryTake(Memory<byte> buffer, out Task change, out bool ignoresCancellation)
    {
        lock (_gate)
        {
            change = _change.Task;
            ignoresCancellation = _ignoresCancellation;
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_sent.Count > 0) return TakeSent(buffer);
            if (_fails) throw new IOException();
            if (_closed) return 0;

            _waiting.TrySetResult();
            return null;
        }
    }

    /// <summary>Copies as much of the first send as fits, keeping the rest for the next read.</summary>
    private int TakeSent(Memory<byte> buffer)
    {
        var first = _sent[0];
        var count = Math.Min(first.Length, buffer.Length);
        first[..count].CopyTo(buffer);

        if (count < first.Length)
            _sent[0] = first[count..];
        else
            _sent.RemoveAt(0);
        return count;
    }

    /// <summary>Wakes a waiting read to look again.</summary>
    private void Signal()
    {
        var changed = _change;
        _change = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        changed.TrySetResult();
    }
}
