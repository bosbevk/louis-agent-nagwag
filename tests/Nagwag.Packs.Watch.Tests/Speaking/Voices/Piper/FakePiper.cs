using System.IO.Pipelines;
using Nagwag.Packs.Watch.Speaking.Voices.Piper;

namespace Nagwag.Packs.Watch.Tests.Speaking.Voices.Piper;

/// <summary>
/// A Piper a test plays by hand, with no program behind it. It speaks and ends when told, and can shrug off its end,
/// which no real program does on cue.
/// </summary>
internal sealed class FakePiper : IPiperChild
{
    /// <summary>How a program ends that was ended from outside, on Windows.</summary>
    private const int EndedFromOutside = -1;

    // Nobody waits for room here, so a test can put 15 seconds of sound in at once.
    private readonly Pipe _sound = new(new PipeOptions(pauseWriterThreshold: 0));
    private readonly TaskCompletionSource _exited = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _killed = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private MemoryStream _words = new();
    private int _exitCode;

    /// <summary>A Piper that has made these samples and is still busy.</summary>
    public FakePiper(byte[] samples)
    {
        Output = _sound.Reader.AsStream();
        using var sound = _sound.Writer.AsStream(leaveOpen: true);
        sound.Write(samples);
    }

    /// <summary>A Piper that ended by itself, this way, after making these samples.</summary>
    public static FakePiper Ended(int exitCode, byte[] samples)
    {
        var piper = new FakePiper(samples);
        piper.End(exitCode);
        return piper;
    }

    /// <summary>What it was started with, or none when it never was.</summary>
    public IReadOnlyList<string>? Arguments { get; private set; }

    /// <summary>The bytes that were written to it.</summary>
    public byte[] Heard => _words.ToArray();

    /// <summary>Whether it was told that no more words come. Letting go of it doesn't count.</summary>
    public bool IsToldAll => !_words.CanWrite;

    /// <summary>Whether it goes on after it was ended, as a program stuck in the system does.</summary>
    public bool ShrugsOffKill { get; init; }

    /// <summary>What ending it throws, or none.</summary>
    public Exception? KillFailure { get; init; }

    /// <summary>What waiting for its end throws, or none.</summary>
    public Exception? WaitFailure { get; init; }

    /// <summary>What asking whether it has ended throws, or none.</summary>
    public Exception? ExitCheckFailure { get; set; }

    /// <summary>Done once it was ended from outside.</summary>
    public Task Killed => _killed.Task;

    /// <summary>Whether the voice let go of it.</summary>
    public bool IsLetGo { get; private set; }

    /// <inheritdoc />
    public Stream Input => _words;

    /// <inheritdoc />
    public Stream Output { get; }

    /// <summary>What it says of itself, with the words in it, as a real program's own errors may have.</summary>
    public Stream Errors { get; } = new MemoryStream("It can't say: a marked sentence"u8.ToArray());

    /// <inheritdoc />
    public bool HasExited => ExitCheckFailure is { } failure ? throw failure : _exited.Task.IsCompleted;

    /// <summary>How it ended. Asking too soon is a mistake, as it is with a real program.</summary>
    public int ExitCode => HasExited ? _exitCode : throw new InvalidOperationException();

    /// <summary>Notes what it was started with, and is the Piper that was started.</summary>
    public FakePiper StartedWith(IReadOnlyList<string> arguments)
    {
        Arguments = arguments;
        return this;
    }

    /// <summary>Makes it fail to take any words, as when it is no longer listening.</summary>
    public void StopListening() => _words = new BrokenWords();

    /// <summary>Ends its sound while it goes on running.</summary>
    public void EndSound() => _sound.Writer.Complete();

    /// <summary>Makes the next read of its sound fail with this, while it goes on running.</summary>
    public void BreakSound(Exception failure) => _sound.Writer.Complete(failure);

    /// <summary>Ends it, this way.</summary>
    public void End(int exitCode)
    {
        _exitCode = exitCode;
        _sound.Writer.Complete();
        _exited.TrySetResult();
    }

    /// <inheritdoc />
    public Task WaitForExitAsync(CancellationToken cancellationToken) =>
        WaitFailure is null ? _exited.Task.WaitAsync(cancellationToken) : Task.FromException(WaitFailure);

    /// <inheritdoc />
    public void Kill()
    {
        if (KillFailure is not null) throw KillFailure;
        if (!ShrugsOffKill) End(EndedFromOutside);
        _killed.TrySetResult();
    }

    /// <summary>Notes that it was let go of.</summary>
    public void Dispose() => IsLetGo = true;

    /// <summary>
    /// A place for words where nobody listens any more. .NET can hold a short sentence back until the flush or the
    /// close, and then only that fails, so here all three do.
    /// </summary>
    private sealed class BrokenWords : MemoryStream
    {
        /// <summary>Fails, as writing to a program that has gone does.</summary>
        public override void Write(byte[] buffer, int offset, int count) => throw new IOException();

        /// <summary>Fails the same way.</summary>
        public override void Flush() => throw new IOException();

        /// <summary>Closes, and fails the first time, when the words held back were still to go.</summary>
        protected override void Dispose(bool disposing)
        {
            var isFirst = CanWrite;
            base.Dispose(disposing);
            if (disposing && isFirst) throw new IOException();
        }
    }
}
