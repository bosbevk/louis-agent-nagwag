namespace Nagwag.Devices.Drivers.Tests.Presence.Hardware.Serial;

/// <summary>
/// A serial port's stream with nothing coming in: a read waits until a test fails it, its token is cancelled or the
/// stream is disposed, which fails it as a closed port does. It counts how often it was disposed.
/// </summary>
internal sealed class HeldStream : Stream
{
    private readonly TaskCompletionSource<int> _held = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _disposals;

    /// <summary>How many times the stream was disposed.</summary>
    public int Disposals => Volatile.Read(ref _disposals);

    /// <summary>Fails every read, the one waiting too, with this exception.</summary>
    public void Fail(Exception failure) => _held.TrySetException(failure);

    /// <summary>Waits for bytes that never come, until the read is failed, cancelled or the stream disposed.</summary>
    public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
        new(_held.Task.WaitAsync(cancellationToken));

    /// <summary>Counts the dispose, and fails a read still waiting.</summary>
    protected override void Dispose(bool disposing)
    {
        Interlocked.Increment(ref _disposals);
        _held.TrySetException(new ObjectDisposedException(nameof(HeldStream)));
        base.Dispose(disposing);
    }

    /// <summary>Only read, never sought.</summary>
    public override bool CanRead => true;

    /// <summary>Never sought.</summary>
    public override bool CanSeek => false;

    /// <summary>Never written.</summary>
    public override bool CanWrite => false;

    /// <summary>Not known, as a port's isn't.</summary>
    public override long Length => throw new NotSupportedException();

    /// <summary>Not known, as a port's isn't.</summary>
    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    /// <summary>Nothing to flush.</summary>
    public override void Flush()
    {
    }

    /// <summary>Only the asynchronous read is used.</summary>
    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    /// <summary>Never sought.</summary>
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    /// <summary>Never sized.</summary>
    public override void SetLength(long value) => throw new NotSupportedException();

    /// <summary>Never written.</summary>
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}
