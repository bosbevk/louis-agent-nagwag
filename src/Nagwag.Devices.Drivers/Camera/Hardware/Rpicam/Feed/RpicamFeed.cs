using System.Threading.Channels;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Children;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Output;

namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Feed;

/// <summary>
/// One running camera program that sends picture after picture. Both its pipes are read from its start until it is
/// gone, also while it ends, so it never stalls on a full one, and at most two pictures wait beside the one under way.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class RpicamFeed : ICameraFeed
{
    /// <summary>How much is read at a time.</summary>
    private const int ChunkBytes = 64 * 1024;

    /// <summary>The program's words when the board had no room for its pictures.</summary>
    private const string NoMemoryWords = "failed to allocate capture buffers";

    private readonly ICameraChild _child;
    private readonly ChildReaper _reaper;
    private readonly FeedOutput _written;
    private readonly RpicamLimits _limits;
    private readonly TimeProvider _clock;
    private readonly Channel<FeedPicture> _pictures = Channel.CreateBounded<FeedPicture>(1);

    // Never disposed: it has no timer, and the reading may still look at it after the program is given up on.
    private readonly CancellationTokenSource _closing = new();
    private readonly Lock _gate = new();
    private readonly Task<StderrTail> _errors;
    private Task? _ending;

    /// <summary>The feed of this program, just started, whose pictures may weigh this much.</summary>
    public RpicamFeed(ICameraChild child, int capBytes, ChildReaper reaper, RpicamLimits limits, TimeProvider clock)
    {
        _child = child;
        _reaper = reaper;
        _written = new FeedOutput(capBytes);
        _limits = limits;
        _clock = clock;

        // Each on a thread of its own, and called off by nothing: a pipe ends when its program does.
        _errors = Task.Run(ReadErrorsAsync);
        _ = Task.Run(() => ReadUntilItEndsAsync(child.Output));
    }

    /// <summary>Whether its program was closed, and was seen to go or was given up on.</summary>
    public bool IsOver
    {
        get
        {
            lock (_gate)
                return _ending is { IsCompleted: true };
        }
    }

    /// <summary>
    /// How warm the camera said it is since its last whole picture, or none. The one who reads its output keeps it here
    /// for whoever gives up waiting, on another thread.
    /// </summary>
    private double? SaidSince
    {
        get
        {
            lock (_gate)
                return field;
        }
        set
        {
            lock (_gate)
                field = value;
        }
    }

    /// <summary>Ends once its first picture is there to be read, or throws why none will come.</summary>
    public async Task WaitForFirstAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _pictures.Reader.WaitToReadAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw new FeedCalledOffException(SaidSince, cancellationToken);
        }
    }

    /// <inheritdoc />
    public async Task<FeedPicture> ReadAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await _pictures.Reader.ReadAsync(cancellationToken);
        }
        catch (ChannelClosedException closed) when (closed.InnerException is { } why)
        {
            throw why;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw new FeedCalledOffException(SaidSince, cancellationToken);
        }
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        lock (_gate)
            return new ValueTask(_ending ??= Task.Run(EndAsync));
    }

    /// <summary>
    /// Kills the program at once if it wasn't closed, for a service that is being let go and waits for nothing more.
    /// </summary>
    public void KillUnlessOver()
    {
        if (!IsOver) _child.Kill();
    }

    /// <summary>
    /// Fails whoever still waits, asks the program to end, and comes back once it is gone or given up on.
    /// </summary>
    private async Task EndAsync()
    {
        _pictures.Writer.TryComplete(new ObjectDisposedException(nameof(RpicamFeed)));
        await _closing.CancelAsync();
        await _reaper.EndAsync(_child);
    }

    /// <summary>Reads what the program says on its errors to their end, and keeps the last of it.</summary>
    private Task<StderrTail> ReadErrorsAsync() =>
        StderrTail.DrainAsync(_child.Errors, _limits.StderrKeptBytes, CancellationToken.None);

    /// <summary>
    /// Hands on every picture until the program ends, writes something that is no picture, or is closed. The first of
    /// these is what every later read hears.
    /// </summary>
    private async Task ReadUntilItEndsAsync(Stream output)
    {
        Exception why;
        try
        {
            await ReadPicturesAsync(output);
            why = await ExplainEndAsync();
        }
        catch (Exception failure) when (failure is CaptureFailedException or OperationCanceledException)
        {
            why = failure;
        }
        catch (Exception unforeseen)
        {
            why = new CaptureFailedException(CameraCause.ReadFailed, null, unforeseen)
            {
                SensorCelsius = _written.SaidCelsius
            };
        }

        // A feed that was closed has said so already, and then this changes nothing.
        _pictures.Writer.TryComplete(why);
        await ThrowAwayAsync(output);
    }

    /// <summary>
    /// Reads the output to its end and hands on each whole picture. One cut off by the end is never handed on.
    /// </summary>
    private async Task ReadPicturesAsync(Stream output)
    {
        var chunk = new byte[ChunkBytes];
        long? last = null;
        int read;
        while ((read = await ReadChunkAsync(output, chunk)) > 0)
        {
            ReadOnlyMemory<byte> left = chunk.AsMemory(0, read);
            while (_written.TakeNext(ref left) is { } written)
            {
                var picture = written.Read(_limits, _clock);

                // A camera that sends one old moment over and over would look well for as long as nobody asks.
                if (picture.SensorTimestamp <= last)
                    throw new CaptureFailedException(CameraCause.TimeInvalid) { SensorCelsius = picture.SensorCelsius };

                last = picture.SensorTimestamp;
                await _pictures.Writer.WriteAsync(picture, _closing.Token);
            }

            SaidSince = _written.SaidCelsius;
        }
    }

    /// <summary>Reads on, or gives none at the end of the output, or when its pipe was torn down.</summary>
    private static async Task<int> ReadChunkAsync(Stream output, byte[] chunk)
    {
        try
        {
            return await output.ReadAsync(chunk, CancellationToken.None);
        }
        catch (Exception torn) when (torn is IOException or ObjectDisposedException)
        {
            return 0;
        }
    }

    /// <summary>Reads what a program still writes that nobody wants any more, so it can end by itself.</summary>
    private static async Task ThrowAwayAsync(Stream output)
    {
        try
        {
            var chunk = new byte[ChunkBytes];
            while (await ReadChunkAsync(output, chunk) > 0)
            {
                // Nothing to do with it.
            }
        }
        catch (Exception)
        {
            // Nobody listens any more, and the program's end is seen to elsewhere.
        }
    }

    /// <summary>
    /// Why the output ended though nobody closed the feed: what the program said of its end, within the reap bound.
    /// </summary>
    private async Task<CaptureFailedException> ExplainEndAsync()
    {
        using var bound = new CancellationTokenSource(_limits.ReapBound, _clock);
        bool isGone = await ChildReaper.EndsByItselfAsync(_child, bound.Token);
        Task heard = _errors.WaitAsync(bound.Token);
        await heard.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        string? said = _errors.IsCompletedSuccessfully ? (await _errors).Text : null;

        // It let go of its output and runs on, so what it does now nobody can tell.
        return new CaptureFailedException(isGone ? CauseOfEnd(said) : CameraCause.ReadFailed, said)
        {
            SensorCelsius = _written.SaidCelsius
        };
    }

    /// <summary>
    /// Why it ended by itself, by its own words. It was never to end, so an exit of zero is a failure too.
    /// </summary>
    private static CameraCause CauseOfEnd(string? said) => said switch
    {
        not null when said.Contains(StillCheck.HeldWords, StringComparison.Ordinal) => CameraCause.HeldElsewhere,
        not null when said.Contains(NoMemoryWords, StringComparison.Ordinal) => CameraCause.NoCameraMemory,
        _ => CameraCause.ExitFailed
    };
}
