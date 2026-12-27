using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Arguments;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Output;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Running;

namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;

/// <summary>
/// The camera module through Raspberry Pi's still utility: one child process for each still, bounded in time and in
/// what it may write, and gone before a capture ends; one called off runs on to its own end or its own time. None is
/// started beside another camera program, neither a child that couldn't be reaped nor one somebody else started.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0004-arguments-as-data.md">the framework's ADR 0004: arguments as data</seealso>
public sealed class RpicamCameraHardware : ICameraHardware, IDisposable
{
    /// <summary>The utility, at its fixed place on the board: never a setting, which could name any program.</summary>
    internal const string Executable = "/usr/bin/rpicam-still";

    /// <summary>The utility's words when another process holds the camera.</summary>
    private const string HeldWords = "failed to acquire camera";

    /// <summary>How much of the still is read at a time.</summary>
    private const int ChunkBytes = 64 * 1024;

    private readonly RpicamLimits _limits;
    private readonly TimeProvider _clock;
    private readonly Func<IReadOnlyList<string>, IStillChild> _start;
    private readonly StillArguments _arguments;
    private readonly ChildReaper _reaper;
    private readonly VacancyCheck _vacancy;
    private readonly Lock _gate = new();
    private bool _busy;
    private bool _warm;
    private bool _disposed;

    /// <summary>The camera on the board, through the installed utility.</summary>
    public RpicamCameraHardware(StillSettings settings, RpicamLimits limits, TimeProvider clock)
        : this(settings, limits, clock, arguments => new ProcessStillChild(Executable, arguments),
            CameraPrograms.OnTheBoard.FindRunning)
    {
    }

    /// <summary>
    /// The camera through whatever child this starts for each still, within its limits, once this finds no camera
    /// program running.
    /// </summary>
    internal RpicamCameraHardware(StillSettings settings, RpicamLimits limits, TimeProvider clock,
        Func<IReadOnlyList<string>, IStillChild> start, Func<RunningProgram?> findRunning)
    {
        string? outside = limits.FindSettingOutside(settings);
        if (outside is not null) throw new ArgumentOutOfRangeException(outside);

        Settings = settings;
        _limits = limits;
        _clock = clock;
        _start = start;
        _arguments = new StillArguments(settings);
        _reaper = new ChildReaper(limits.ReapBound, clock);
        _vacancy = new VacancyCheck(findRunning, limits.LeftoverWait, clock);
    }

    /// <summary>The working numbers its stills are taken with.</summary>
    public StillSettings Settings { get; }

    /// <inheritdoc />
    public bool HoldsAChild => _reaper.HoldsAChild;

    /// <summary>None: it keeps no camera open, so there is none to lose.</summary>
    public CameraLoss? Lost => null;

    /// <inheritdoc />
    public Task<CameraStill> ProveAsync(CancellationToken cancellationToken) =>
        CaptureStillAsync(PictureRequest.Usual, cancellationToken);

    /// <inheritdoc />
    public async Task<CameraStill> CaptureStillAsync(PictureRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // The utility sends the lens past its reach without a word, so it is never asked to. That is the caller's
        // mistake and no failure of the module.
        if (!_limits.Allows(request)) throw new ArgumentOutOfRangeException(nameof(request));

        var arguments = _arguments.For(request);
        var timeout = Take(request.Focus);
        bool captured = false;
        try
        {
            // The still's own time begins only after this, so waiting for another program takes nothing from it.
            await _vacancy.EnsureVacantAsync(cancellationToken);
            var still = await RunAsync(request.Focus, arguments, timeout);

            // It came whole, so the camera is warm, whether or not anyone still waits for it. Only then is the caller
            // asked about: a failure has already been told as itself, and the picture of one who left goes to nobody.
            captured = true;
            cancellationToken.ThrowIfCancellationRequested();
            return still;
        }
        finally
        {
            Release(captured);
        }
    }

    /// <inheritdoc />
    public Task CloseAsync() => Task.CompletedTask;

    /// <summary>Lets go of a child that couldn't be reaped, if one is held, and refuses every capture after.</summary>
    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            _reaper.Dispose();
        }
    }

    /// <summary>
    /// Runs one child to its end: its still read up to the cap and its errors drained, each apart from the wait for
    /// its exit, all within the capture's own time. It never hears of its caller, so nobody who leaves cuts it short.
    /// </summary>
    private async Task<CameraStill> RunAsync(PictureFocus asked, IReadOnlyList<string> arguments, TimeSpan timeout)
    {
        // Made before the child, so from its start on nothing can throw without the child being ended.
        using var timer = new CancellationTokenSource(timeout, _clock);
        var child = Start(arguments);

        Task<StderrTail>? errors = null;
        (byte[] Written, string Said, int ExitCode)? ended = null;
        var cause = CameraCause.TimedOut;
        Exception? unforeseen = null;
        try
        {
            var output = ReadOutputAsync(child.Output, timer.Token);
            errors = StderrTail.DrainAsync(child.Errors, _limits.StderrKeptBytes, timer.Token);

            // Each wait gives up when the time runs out, even where a pipe's own read can't be called off.
            if (await output.WaitAsync(timer.Token) is { } written)
            {
                var said = await errors.WaitAsync(timer.Token);
                await child.WaitForExitAsync(timer.Token);
                ended = (written, said.Text, child.ExitCode);
            }
            else
            {
                cause = CameraCause.JpegOversized;
            }
        }
        catch (OperationCanceledException) when (timer.IsCancellationRequested)
        {
            // Out of time before the child ended on its own: it is ended below.
        }
        catch (Exception failure)
        {
            // Nobody foresaw this one, and the child may still be starting the camera, where a kill can leave it stuck.
            // So it runs on to its own end or its own time, and only then is it ended below.
            cause = CameraCause.ReadFailed;
            unforeseen = failure;
            await WaitForItsOwnEndAsync(child, timer.Token);
        }

        if (ended is not { } whole) return await EndEarlyAsync(child, cause, unforeseen, errors);

        child.Dispose();
        return Judge(whole.Written, asked, whole.ExitCode, whole.Said);
    }

    /// <summary>Waits until this child has ended by itself or its time is over, whichever comes first.</summary>
    private static async Task WaitForItsOwnEndAsync(IStillChild child, CancellationToken itsTime)
    {
        try
        {
            await child.WaitForExitAsync(itsTime);
        }
        catch (Exception)
        {
            // Its time is over, or nobody can say whether it has ended: then the rest of its time goes by.
            var over = Task.Delay(Timeout.InfiniteTimeSpan, itsTime);
            await over.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    /// <summary>
    /// Ends a child that ran out of time or of room, or that nobody could read, then throws why: this cause, with the
    /// failure underneath if there was one, unless the child wouldn't go.
    /// </summary>
    private async Task<CameraStill> EndEarlyAsync(IStillChild child, CameraCause cause, Exception? unforeseen,
        Task<StderrTail>? errors)
    {
        long since = _clock.GetTimestamp();
        if (!await _reaper.EndAsync(child))
            throw new CaptureFailedException(CameraCause.Unreapable, null, unforeseen);

        // A failure nobody foresaw is told itself, since what the utility said doesn't explain it.
        if (unforeseen is not null || errors is null) throw new CaptureFailedException(cause, null, unforeseen);
        throw new CaptureFailedException(cause, await SaidByAsync(errors, since));
    }

    /// <summary>
    /// What the utility had said when it was ended, or none if its errors didn't end within the reap bound, counted
    /// from this moment.
    /// </summary>
    private async Task<string?> SaidByAsync(Task<StderrTail> errors, long since)
    {
        // The errors end a moment after the child does, so they get what the ending left of its bound.
        var left = _limits.ReapBound - _clock.GetElapsedTime(since);
        Task drained = errors.WaitAsync(left > TimeSpan.Zero ? left : TimeSpan.Zero, _clock);
        await drained.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        return errors.IsCompletedSuccessfully ? errors.Result.Text : null;
    }

    /// <summary>
    /// The still a child that ended on its own gave, or why it isn't one: a failing exit, named as a held camera
    /// when the utility said so, comes first, since an exit of 0 proves nothing until the still is checked.
    /// </summary>
    private CameraStill Judge(byte[] written, PictureFocus asked, int exitCode, string said)
    {
        if (exitCode != 0 && said.Contains(HeldWords, StringComparison.Ordinal))
            throw new CaptureFailedException(CameraCause.HeldElsewhere, said);
        if (exitCode != 0) throw new CaptureFailedException(CameraCause.ExitFailed, said);

        // Only the JPEG is judged: the metadata after it may be missing or junk and never fails the still.
        var still = StillOutput.Split(written, asked);
        if (still is null || !_limits.IsWholeJpeg(still.Jpeg))
            throw new CaptureFailedException(CameraCause.JpegInvalid, said);
        return still;
    }

    /// <summary>
    /// Reads the output to its end, or gives none as soon as it passes the cap; a pipe torn down ends what was read.
    /// </summary>
    private async Task<byte[]?> ReadOutputAsync(Stream output, CancellationToken cancellationToken)
    {
        // The cap counts everything written, the metadata after the JPEG too.
        using var written = new MemoryStream();
        var chunk = new byte[ChunkBytes];
        try
        {
            int read;
            while ((read = await output.ReadAsync(chunk, cancellationToken)) > 0)
            {
                written.Write(chunk, 0, read);
                if (written.Length > Settings.JpegCapBytes) return null;
            }
        }
        catch (Exception torn) when (torn is IOException or ObjectDisposedException)
        {
            // The child's end of the pipe went away mid-read; what came is judged as it is.
        }

        return written.ToArray();
    }

    /// <summary>Starts the child, or fails the capture as a start failure carrying why.</summary>
    private IStillChild Start(IReadOnlyList<string> arguments)
    {
        try
        {
            return _start(arguments);
        }
        catch (Exception failure)
        {
            throw new CaptureFailedException(CameraCause.StartFailed, null, failure);
        }
    }

    /// <summary>
    /// Takes the camera for one capture and gives its time: a search's own, or else cold until a still has come back.
    /// It is refused while another capture runs or a child that couldn't be reaped may still hold the camera.
    /// </summary>
    private TimeSpan Take(PictureFocus focus)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_busy) throw new InvalidOperationException();
            if (_reaper.HoldsAChild) throw new CaptureFailedException(CameraCause.Unreapable);
            _busy = true;
            return focus switch
            {
                PictureFocus.Automatic => Settings.FocusTimeout,
                _ when _warm => Settings.WarmTimeout,
                _ => Settings.ColdTimeout
            };
        }
    }

    /// <summary>Lets the camera go after a capture, warm for good once one gave a still.</summary>
    private void Release(bool captured)
    {
        lock (_gate)
        {
            _busy = false;
            _warm |= captured;
        }
    }
}
