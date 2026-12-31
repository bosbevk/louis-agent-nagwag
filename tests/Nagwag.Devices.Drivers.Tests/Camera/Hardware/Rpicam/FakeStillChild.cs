using System.Threading.Channels;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Children;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam;

/// <summary>
/// A still utility a test plays by hand: it writes and ends when told, says when it was killed, and can be made to
/// shrug off a kill or to keep its output open after it ends, which no real child can be made to do on cue. Given an
/// input, it plays a program that can be asked to end.
/// </summary>
internal sealed class FakeStillChild : ICameraChild
{
    /// <summary>The exit code a killed child gives, as a process ended by SIGKILL does.</summary>
    public const int KilledExit = 137;

    /// <summary>How long a test waits in real time for a capture its fake clock has already decided.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private readonly ScriptedPipe _output = new();
    private readonly ScriptedPipe _errors = new();
    private readonly TaskCompletionSource<int> _exited = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _killed = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _endAwaited = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>A child started with these arguments.</summary>
    private FakeStillChild(IReadOnlyList<string> arguments) => Arguments = arguments;

    /// <summary>The metadata line that holds the sensor's time, as the utility writes it.</summary>
    public const string WallClockLine = "FrameWallClock=1797973200123456700";

    /// <summary>The moment that line names, to the tick.</summary>
    public static DateTimeOffset WallClock { get; } =
        new DateTimeOffset(2026, 12, 22, 21, 0, 0, TimeSpan.Zero).AddTicks(1_234_567);

    /// <summary>A small whole still, starting FF D8 and ending FF D9, well over the smallest a still may be.</summary>
    public static byte[] Jpeg { get; } = [0xFF, 0xD8, .. new byte[2044], 0xFF, 0xD9];

    /// <summary>Where the header of the still with a thumbnail ends, right after the thumbnail inside it.</summary>
    public const int HeaderEnd = 1528;

    /// <summary>
    /// A whole still as the utility writes it: a header that states its own length, with a thumbnail over the smallest
    /// a still may be at its end, and then the main picture.
    /// </summary>
    // The header's stated length, 05 F4 or 1524, counts its own two bytes, the 18 of EXIF and the thumbnail's 1504, but
    // not the FF E1 before it. The main picture's bytes are above ASCII, as a real one's are.
    public static byte[] JpegWithThumbnail { get; } =
    [
        0xFF, 0xD8, 0xFF, 0xE1, 0x05, 0xF4, .. new byte[18],
        0xFF, 0xD8, .. Enumerable.Repeat((byte)0xA5, 1500), 0xFF, 0xD9,
        .. Enumerable.Repeat((byte)0xA5, 4000), 0xFF, 0xD9
    ];

    /// <summary>The small still, whose metadata says that the camera is cool.</summary>
    public static byte[] CoolStill => WithMetadata("SensorTemperature=40.000000");

    /// <summary>The small still followed by metadata text holding this line, as the utility writes it.</summary>
    public static byte[] WithMetadata(string line) => WithMetadata(Jpeg, line);

    /// <summary>These bytes of a still followed by metadata text holding this line.</summary>
    public static byte[] WithMetadata(byte[] still, string line) =>
        [.. still, .. System.Text.Encoding.ASCII.GetBytes($"ExposureTime=33251\n{line}\nAnalogueGain=1.5\n\n")];

    /// <summary>The arguments the adapter started it with.</summary>
    public IReadOnlyList<string> Arguments { get; }

    /// <summary>Whether a kill leaves it running, as a child stuck in the kernel does.</summary>
    public bool ShrugsOffKill { get; set; }

    /// <summary>Whether its output stays open after it ends, as when a child of its own still holds the pipe.</summary>
    public bool KeepsOutputOpen { get; set; }

    /// <summary>Whether its errors stay open after it ends and is let go, as a real process leaves them.</summary>
    public bool KeepsErrorsOpen { get; set; }

    /// <summary>What its kill throws, when the system refuses it for a reason nobody foresaw.</summary>
    public Exception? KillFailure { get; set; }

    /// <summary>What a wait for its end throws, when the system can't say whether it ended.</summary>
    public Exception? WaitFailure { get; set; }

    /// <summary>What the question whether it has ended throws, when the system can't answer it.</summary>
    public Exception? HasExitedFailure { get; set; }

    /// <summary>Done once the adapter has killed it.</summary>
    public Task Killed => _killed.Task;

    /// <summary>Done once the adapter waits for its end, so what became of its output is known by then.</summary>
    public Task EndAwaited => _endAwaited.Task;

    /// <summary>How many times the adapter has killed it.</summary>
    public int Kills { get; private set; }

    /// <summary>Whether the adapter has let it go.</summary>
    public bool IsDisposed { get; private set; }

    /// <summary>
    /// Whether something it wrote still waits in its output. A real program with too much waiting there stands still.
    /// </summary>
    public bool HasOutputWaiting => _output.HasMore;

    /// <summary>Where it is asked to end; none unless a test gives it one, as a still's program has none.</summary>
    public Stream? Input { get; set; }

    /// <inheritdoc />
    public Stream Output => _output;

    /// <inheritdoc />
    public Stream Errors => _errors;

    /// <inheritdoc />
    public bool HasExited => HasExitedFailure is null ? _exited.Task.IsCompleted : throw HasExitedFailure;

    /// <summary>Its exit code, refused while it still runs, as a real process refuses it.</summary>
    /// <exception cref="InvalidOperationException">The child hasn't ended.</exception>
    public int ExitCode => HasExited ? _exited.Task.Result : throw new InvalidOperationException();

    /// <summary>A start that hands out a new fake child each time and keeps them in order in this list.</summary>
    public static Func<IReadOnlyList<string>, ICameraChild> StartingInto(List<FakeStillChild> started) =>
        arguments =>
        {
            var child = new FakeStillChild(arguments);
            started.Add(child);
            return child;
        };

    /// <summary>
    /// Waits for a capture the test has already decided, failing if it doesn't finish in real time, and gives what
    /// it threw, or none when it gave a still.
    /// </summary>
    public static async Task<Exception?> OutcomeOfAsync(Task capture)
    {
        var first = await Task.WhenAny(capture, Task.Delay(Patience));
        Assert.That(first, Is.SameAs(capture), "the capture never finished");
        try
        {
            await capture;
            return null;
        }
        catch (Exception failure)
        {
            return failure;
        }
    }

    /// <summary>Writes these bytes as the still, leaving the output open.</summary>
    public void WriteOutput(byte[] bytes) => _output.Write(bytes);

    /// <summary>Writes these words as its errors, leaving them open.</summary>
    public void WriteErrors(string words) => _errors.Write(System.Text.Encoding.UTF8.GetBytes(words));

    /// <summary>Makes the next read of its output fail with this, though the child still runs.</summary>
    public void FailOutput(Exception failure) => _output.Fail(failure);

    /// <summary>
    /// Closes its output and its errors, each unless it is kept open, and runs on, as a process may before it ends.
    /// </summary>
    public void CloseItsPipes()
    {
        if (!KeepsOutputOpen) _output.Close();
        if (!KeepsErrorsOpen) _errors.Close();
    }

    /// <summary>Writes this still and these errors, closes both and ends with this code.</summary>
    public void Exit(int exitCode, byte[] output, string errors = "")
    {
        _output.Write(output);
        _errors.Write(System.Text.Encoding.UTF8.GetBytes(errors));
        End(exitCode);
    }

    /// <inheritdoc />
    public Task WaitForExitAsync(CancellationToken cancellationToken)
    {
        _endAwaited.TrySetResult();
        return WaitFailure is null ? _exited.Task.WaitAsync(cancellationToken) : Task.FromException(WaitFailure);
    }

    /// <inheritdoc />
    public void Kill()
    {
        if (KillFailure is not null) throw KillFailure;
        Kills++;
        _killed.TrySetResult();
        if (!ShrugsOffKill) End(KilledExit);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        IsDisposed = true;
        Input?.Dispose();
        _output.Close();
        if (!KeepsErrorsOpen) _errors.Close();
    }

    /// <summary>Ends the child with this code, closing each of its streams unless it is kept open.</summary>
    private void End(int exitCode)
    {
        CloseItsPipes();
        _exited.TrySetResult(exitCode);
    }

    /// <summary>
    /// One of the child's pipes: what the test writes comes out in order, a read waits for more, and it ends once
    /// closed. A read honours its token, as a pipe on Linux does.
    /// </summary>
    private sealed class ScriptedPipe : Stream
    {
        private readonly Channel<byte[]> _chunks = Channel.CreateUnbounded<byte[]>();
        private byte[] _current = [];
        private int _at;

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        /// <summary>Whether something was written that no read has taken yet.</summary>
        public bool HasMore => _chunks.Reader.TryPeek(out _);

        /// <summary>Puts these bytes in the pipe for the next reads.</summary>
        public void Write(byte[] bytes) => _chunks.Writer.TryWrite(bytes);

        /// <summary>Fails the pipe, so the read after what was written throws this.</summary>
        public void Fail(Exception failure) => _chunks.Writer.TryComplete(failure);

        /// <summary>Gives the next bytes the test wrote, waiting for some, or none once the pipe is closed.</summary>
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer,
            CancellationToken cancellationToken = default)
        {
            while (_at == _current.Length)
            {
                if (!await _chunks.Reader.WaitToReadAsync(cancellationToken)) return 0;
                _current = await _chunks.Reader.ReadAsync(cancellationToken);
                _at = 0;
            }

            int count = Math.Min(buffer.Length, _current.Length - _at);
            _current.AsMemory(_at, count).CopyTo(buffer);
            _at += count;
            return count;
        }

        /// <summary>Closes the pipe, so reads end once what was written is read.</summary>
        protected override void Dispose(bool disposing)
        {
            _chunks.Writer.TryComplete();
            base.Dispose(disposing);
        }

        /// <summary>A pipe read only waits, so it is never read without waiting.</summary>
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        /// <summary>Nothing to flush on a pipe that is only read.</summary>
        public override void Flush()
        {
        }

        /// <summary>A pipe can't seek.</summary>
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        /// <summary>A pipe has no length to set.</summary>
        public override void SetLength(long value) => throw new NotSupportedException();

        /// <summary>The child's end is the test's, never the adapter's.</summary>
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
