namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Fakes;

/// <summary>
/// The input of a program a test plays by hand: it keeps every byte that reached it, says when somebody wrote and
/// whether it was closed, and can go wrong the ways a stream may.
/// </summary>
internal sealed class ScriptedInput(InputFault fault = InputFault.None) : Stream
{
    private readonly TaskCompletionSource _asked = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly List<byte> _keptBack = [];
    private readonly List<byte> _received = [];

    /// <summary>Done once somebody has written to it, whatever became of that.</summary>
    public Task Asked => _asked.Task;

    /// <summary>Everything that was written and sent on, as text.</summary>
    public string Received => System.Text.Encoding.ASCII.GetString([.. _received]);

    /// <summary>Whether somebody has closed it.</summary>
    public bool IsClosed { get; private set; }

    /// <inheritdoc />
    public override bool CanRead => false;

    /// <inheritdoc />
    public override bool CanSeek => false;

    /// <inheritdoc />
    public override bool CanWrite => true;

    /// <inheritdoc />
    public override long Length => throw new NotSupportedException();

    /// <inheritdoc />
    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    /// <summary>
    /// Keeps these bytes back until they are sent on, unless it is broken. One that never comes back doesn't even when
    /// it is called off.
    /// </summary>
    public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
    {
        _asked.TrySetResult();
        if (fault == InputFault.BreaksAtTheWrite) return ValueTask.FromException(new IOException());

        _keptBack.AddRange(buffer.ToArray());
        return fault == InputFault.NeverComesBack ? new ValueTask(new TaskCompletionSource().Task) : default;
    }

    /// <summary>Sends on what was written, which is where a stream that keeps it back says that it is broken.</summary>
    public override Task FlushAsync(CancellationToken cancellationToken)
    {
        if (fault == InputFault.BreaksAtTheFlush) return Task.FromException(new IOException());

        _received.AddRange(_keptBack);
        _keptBack.Clear();
        return Task.CompletedTask;
    }

    /// <summary>Nobody writes to a program's input without waiting for it.</summary>
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    /// <summary>Nobody sends it on without waiting for it, either.</summary>
    public override void Flush() => throw new NotSupportedException();

    /// <summary>A program's input is only written to.</summary>
    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    /// <summary>A pipe can't seek.</summary>
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    /// <summary>A pipe has no length to set.</summary>
    public override void SetLength(long value) => throw new NotSupportedException();

    /// <summary>Closes it.</summary>
    protected override void Dispose(bool disposing)
    {
        IsClosed = true;
        base.Dispose(disposing);
    }
}
