using System.Globalization;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Output;

namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;

/// <summary>
/// The camera module through Raspberry Pi's still utility: one child process for each still, bounded in time and in
/// what it may write, and killed and reaped before a capture ends. A child that can't be reaped is kept, and every
/// capture fails at once until it is gone, so no second child ever meets the first on the camera.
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

    private readonly StillSettings _settings;
    private readonly RpicamLimits _limits;
    private readonly TimeProvider _clock;
    private readonly Func<IReadOnlyList<string>, IStillChild> _start;
    private readonly IReadOnlyList<string> _arguments;
    private readonly ChildReaper _reaper;
    private readonly Lock _gate = new();
    private bool _busy;
    private bool _warm;
    private bool _disposed;

    /// <summary>The camera on the board, through the installed utility.</summary>
    public RpicamCameraHardware(StillSettings settings, RpicamLimits limits, TimeProvider clock)
        : this(settings, limits, clock, arguments => new ProcessStillChild(Executable, arguments))
    {
    }

    /// <summary>The camera through whatever child this starts for each still, within its limits.</summary>
    internal RpicamCameraHardware(StillSettings settings, RpicamLimits limits, TimeProvider clock,
        Func<IReadOnlyList<string>, IStillChild> start)
    {
        string? outside = limits.FindSettingOutside(settings);
        if (outside is not null) throw new ArgumentOutOfRangeException(outside);

        _settings = settings;
        _limits = limits;
        _clock = clock;
        _start = start;
        _arguments = ArgumentsFor(settings);
        _reaper = new ChildReaper(limits.ReapBound, clock);
    }

    /// <inheritdoc />
    public bool HoldsAChild => _reaper.HoldsAChild;

    /// <inheritdoc />
    public async Task<CameraStill> CaptureStillAsync(PictureRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Every still is asked for with the lens held, so a picture asked for any other way is refused, never quietly
        // taken as a usual one. It is no failure of the module.
        if (request.Focus is not PictureFocus.Held) throw new NotSupportedException();

        var timeout = Take();
        bool captured = false;
        try
        {
            var still = await RunAsync(timeout, cancellationToken);
            captured = true;
            return still;
        }
        finally
        {
            Release(captured);
        }
    }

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
    /// its exit, all within the capture's time or the caller's call-off.
    /// </summary>
    private async Task<CameraStill> RunAsync(TimeSpan timeout, CancellationToken cancellationToken)
    {
        // Made before the child, so from its start on nothing can throw without the child being ended.
        using var timer = new CancellationTokenSource(timeout, _clock);
        using var bounded = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timer.Token);
        var child = Start();

        Task<StderrTail>? errors = null;
        (byte[] Written, string Said, int ExitCode)? ended = null;
        var cause = CameraCause.TimedOut;
        Exception? unforeseen = null;
        try
        {
            var output = ReadOutputAsync(child.Output, bounded.Token);
            errors = StderrTail.DrainAsync(child.Errors, _limits.StderrKeptBytes, bounded.Token);

            // Each wait gives up when the time runs out, even where a pipe's own read can't be called off.
            if (await output.WaitAsync(bounded.Token) is { } written)
            {
                var said = await errors.WaitAsync(bounded.Token);
                await child.WaitForExitAsync(bounded.Token);
                ended = (written, said.Text, child.ExitCode);
            }
            else
            {
                cause = CameraCause.JpegOversized;
            }
        }
        catch (OperationCanceledException) when (bounded.IsCancellationRequested)
        {
            // Out of time or called off before the child ended on its own: it is ended below.
        }
        catch (Exception failure)
        {
            // Nobody foresaw this one, so the child may still run: it is ended below like any other.
            cause = CameraCause.ReadFailed;
            unforeseen = failure;
        }

        // A still that ran out of its own time, passed its cap or whose read failed keeps that reason even if its
        // caller leaves while the child is being ended, so a program that hung is never taken for a caller who gave up.
        bool failedFirst = timer.IsCancellationRequested || cause != CameraCause.TimedOut;
        var callOff = failedFirst ? CancellationToken.None : cancellationToken;
        if (ended is not { } whole) return await EndEarlyAsync(child, cause, unforeseen, errors, callOff);

        child.Dispose();
        return Judge(whole.Written, whole.ExitCode, whole.Said);
    }

    /// <summary>
    /// Ends a child that didn't finish on its own, then throws why: this cause, with the failure underneath if there
    /// was one, unless the child wouldn't go or this token was called off.
    /// </summary>
    private async Task<CameraStill> EndEarlyAsync(IStillChild child, CameraCause cause, Exception? unforeseen,
        Task<StderrTail>? errors, CancellationToken cancellationToken)
    {
        long since = _clock.GetTimestamp();
        if (!await _reaper.EndAsync(child))
            throw new CaptureFailedException(CameraCause.Unreapable, null, unforeseen);
        cancellationToken.ThrowIfCancellationRequested();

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
    private CameraStill Judge(byte[] written, int exitCode, string said)
    {
        if (exitCode != 0 && said.Contains(HeldWords, StringComparison.Ordinal))
            throw new CaptureFailedException(CameraCause.HeldElsewhere, said);
        if (exitCode != 0) throw new CaptureFailedException(CameraCause.ExitFailed, said);

        // Only the JPEG is judged: the metadata after it may be missing or junk and never fails the still.
        var still = StillOutput.Split(written);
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
                if (written.Length > _settings.JpegCapBytes) return null;
            }
        }
        catch (Exception torn) when (torn is IOException or ObjectDisposedException)
        {
            // The child's end of the pipe went away mid-read; what came is judged as it is.
        }

        return written.ToArray();
    }

    /// <summary>Starts the child, or fails the capture as a start failure carrying why.</summary>
    private IStillChild Start()
    {
        try
        {
            return _start(_arguments);
        }
        catch (Exception failure)
        {
            throw new CaptureFailedException(CameraCause.StartFailed, null, failure);
        }
    }

    /// <summary>
    /// Takes the camera for one capture and gives its time, cold until a still has come back; or refuses it while
    /// another capture runs or a child that couldn't be reaped may still hold the camera.
    /// </summary>
    private TimeSpan Take()
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_busy) throw new InvalidOperationException();
            if (_reaper.HoldsAChild) throw new CaptureFailedException(CameraCause.Unreapable);
            _busy = true;
            return _warm ? _settings.WarmTimeout : _settings.ColdTimeout;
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

    /// <summary>
    /// The utility's arguments, each one item of data: no preview, the size and quality, a settle or the first frame,
    /// the lens held at a position, and the still to standard output with its metadata after it as text. No autofocus
    /// cycle is ever asked for.
    /// </summary>
    private static IReadOnlyList<string> ArgumentsFor(StillSettings settings)
    {
        var arguments = new List<string>
        {
            "--nopreview",
            "--width",
            Number(settings.Width),
            "--height",
            Number(settings.Height),
            "--quality",
            Number(settings.Quality)
        };

        // A timeout of zero would run for ever, so no settle takes the first frame instead.
        arguments.AddRange(settings.Settle == TimeSpan.Zero
            ? ["--immediate"]
            : ["-t", Number((long)settings.Settle.TotalMilliseconds)]);
        arguments.AddRange(["--lens-position", settings.LensDioptres is { } lens ? Number(lens) : "default"]);
        arguments.AddRange(["-o", "-"]);

        // The metadata follows the JPEG on the same pipe, in the text form: one name and value a line, flushed.
        arguments.AddRange(["--metadata", "-", "--metadata-format", "txt"]);
        return arguments;
    }

    /// <summary>A number as the utility reads it, the same in every culture.</summary>
    private static string Number(IFormattable value) => value.ToString(null, CultureInfo.InvariantCulture);
}
