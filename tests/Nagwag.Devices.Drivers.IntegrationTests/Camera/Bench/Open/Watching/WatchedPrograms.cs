using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Children;

namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench.Open.Watching;

/// <summary>
/// Every program the open camera started in a run, in order, with how each one ended: by itself, or because it was
/// killed.
/// </summary>
internal sealed class WatchedPrograms
{
    private readonly Lock _gate = new();
    private readonly List<WatchedProgram> _started = [];

    /// <summary>How each one ended, in the order they were started.</summary>
    public IReadOnlyList<ProgramEnd> Ends
    {
        get
        {
            lock (_gate)
                return [.. _started.Select(program => program.End)];
        }
    }

    /// <summary>This start, with each program it gives watched from then on.</summary>
    public Func<IReadOnlyList<string>, ICameraChild> Watching(Func<IReadOnlyList<string>, ICameraChild> start) =>
        arguments =>
        {
            var program = new WatchedProgram(start(arguments));
            lock (_gate) _started.Add(program);
            return program;
        };

    /// <summary>How a program ended.</summary>
    internal enum ProgramEnd
    {
        /// <summary>Nobody saw it go, so it may be there still.</summary>
        NotSeenGone,

        /// <summary>It went without a kill, asked to or not.</summary>
        ByItself,

        /// <summary>It was killed while it still ran.</summary>
        Killed
    }

    /// <summary>One program, which remembers whether it was killed and whether it was seen to go.</summary>
    private sealed class WatchedProgram(ICameraChild program) : ICameraChild
    {
        private volatile bool _wasKilled;
        private volatile bool _isGone;

        /// <summary>How it ended, as far as anybody saw.</summary>
        public ProgramEnd End => (_isGone, _wasKilled) switch
        {
            (false, _) => ProgramEnd.NotSeenGone,
            (_, true) => ProgramEnd.Killed,
            _ => ProgramEnd.ByItself
        };

        /// <inheritdoc />
        public Stream? Input => program.Input;

        /// <inheritdoc />
        public Stream Output => program.Output;

        /// <inheritdoc />
        public Stream Errors => program.Errors;

        /// <inheritdoc />
        public bool HasExited => program.HasExited;

        /// <inheritdoc />
        public int ExitCode => program.ExitCode;

        /// <inheritdoc />
        public async Task WaitForExitAsync(CancellationToken cancellationToken)
        {
            await program.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
            _isGone = true;
        }

        /// <inheritdoc />
        public void Kill()
        {
            // One that had gone already is killed for nothing, and that is no kill.
            if (!_isGone) _wasKilled = true;
            program.Kill();
        }

        /// <inheritdoc />
        public void Dispose() => program.Dispose();
    }
}
