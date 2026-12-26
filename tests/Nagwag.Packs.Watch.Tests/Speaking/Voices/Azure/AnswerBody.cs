namespace Nagwag.Packs.Watch.Tests.Speaking.Voices.Azure;

/// <summary>
/// The body of a pretend answer: these bytes, and then its end, a failure or silence. It says whether anybody read it
/// and whether it was let go.
/// </summary>
public sealed class AnswerBody(byte[] sent, Exception? failure = null) : Stream
{
    private readonly TaskCompletionSource _drained = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _at;

    /// <summary>Whether it stays open with nothing more to give, once its bytes are read.</summary>
    public bool StaysOpen { get; init; }

    /// <summary>Done once all its bytes were read and somebody waits for more.</summary>
    public Task Drained => _drained.Task;

    /// <summary>Whether anybody asked it for a byte.</summary>
    public bool WasRead { get; private set; }

    /// <summary>Whether whoever got it has let it go.</summary>
    public bool IsClosed { get; private set; }

    /// <inheritdoc />
    public override bool CanRead => true;

    /// <inheritdoc />
    public override bool CanSeek => false;

    /// <inheritdoc />
    public override bool CanWrite => false;

    /// <inheritdoc />
    public override long Length => throw new NotSupportedException();

    /// <inheritdoc />
    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    /// <summary>Gives the next bytes, and after the last one ends, fails or waits.</summary>
    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        WasRead = true;
        var count = Math.Min(buffer.Length, sent.Length - _at);
        sent.AsMemory(_at, count).CopyTo(buffer);
        _at += count;
        if (count > 0)
            return count;

        _drained.TrySetResult();
        if (failure is not null)
            throw failure;

        if (StaysOpen)
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);

        return 0;
    }

    /// <inheritdoc />
    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    /// <inheritdoc />
    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    /// <inheritdoc />
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    /// <inheritdoc />
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    /// <inheritdoc />
    public override void SetLength(long value) => throw new NotSupportedException();

    /// <summary>There is nothing to flush.</summary>
    public override void Flush()
    {
    }

    /// <summary>Remembers that it was let go.</summary>
    protected override void Dispose(bool disposing)
    {
        IsClosed = true;
        base.Dispose(disposing);
    }
}
