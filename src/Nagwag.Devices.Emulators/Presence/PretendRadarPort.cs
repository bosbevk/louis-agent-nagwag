using Nagwag.Devices.Drivers.Presence.Hardware;

namespace Nagwag.Devices.Emulators.Presence;

/// <summary>
/// The pretend radar's serial port: each open gives a fresh pretend link a test can wait for by its number, and a
/// test can make the next opens fail, as a port that is gone.
/// </summary>
/// <remarks>
/// Fowler's fake, at the presence driver's serial port, so the reader's reopening is proved with no radar wired.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0001-three-standing-rules.md">decision record 0001: every device tool has a pretend twin, built first</seealso>
public sealed class PretendRadarPort : IRadarSerialPort
{
    private readonly Lock _gate = new();
    private readonly List<TaskCompletionSource<PretendRadarConnection>> _links = [];
    private int _opened;
    private int _opensToFail;
    private int _tries;

    /// <summary>How many times the port was asked to open, the tries that failed included.</summary>
    public int Tries
    {
        get
        {
            lock (_gate)
                return _tries;
        }
    }

    /// <summary>Makes the next open fail, one more for each call.</summary>
    public void FailNextOpen()
    {
        lock (_gate)
            _opensToFail++;
    }

    /// <summary>The link the port gave at that open, counting from one and only the opens that worked.</summary>
    public Task<PretendRadarConnection> OpenedAsync(int number)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(number, 1);
        lock (_gate)
            return LinkAt(number).Task;
    }

    /// <summary>Opens a fresh pretend link, unless a test made this open fail or its caller gave up.</summary>
    public Task<IRadarConnection> OpenAsync(CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled<IRadarConnection>(cancellationToken);

        lock (_gate)
        {
            _tries++;
            if (_opensToFail > 0)
            {
                _opensToFail--;
                return Task.FromException<IRadarConnection>(new IOException());
            }

            var link = new PretendRadarConnection();
            _opened++;
            LinkAt(_opened).TrySetResult(link);
            return Task.FromResult<IRadarConnection>(link);
        }
    }

    /// <summary>The place of the link at that open, made the first time either side asks for it.</summary>
    private TaskCompletionSource<PretendRadarConnection> LinkAt(int number)
    {
        while (_links.Count < number)
            _links.Add(new TaskCompletionSource<PretendRadarConnection>(
                TaskCreationOptions.RunContinuationsAsynchronously));
        return _links[number - 1];
    }
}
