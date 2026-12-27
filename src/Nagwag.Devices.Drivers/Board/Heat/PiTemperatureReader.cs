using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Drivers.Board.Heat.Hardware;

namespace Nagwag.Devices.Drivers.Board.Heat;

/// <summary>
/// Tells whoever asks how warm the Pi's chip is, at most 2 seconds later. A number that is too old, or that no such
/// chip can have, is none, and never 0.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class PiTemperatureReader(IPiThermometer thermometer, TimeProvider clock)
{
    private readonly Lock _gate = new();

    // The read itself, which may hang for days, and the wait for it, which its deadline ends.
    private Task _lastRead = Task.CompletedTask;
    private Task _lastWait = Task.CompletedTask;
    private int _startedReads;

    private volatile PiTemperature? _latest;

    /// <summary>How many reads it has begun, one that hangs included.</summary>
    public int StartedReads => Volatile.Read(ref _startedReads);

    /// <summary>
    /// Reads the chip's temperature anew, or takes part in a read that is under way. When that gives no number, the
    /// last one stands in for it until it is too old. A caller who gives up ends only their own waiting.
    /// </summary>
    public async Task<PiTemperature?> ReadAsync(CancellationToken cancellationToken)
    {
        await JoinARead().WaitAsync(cancellationToken);

        return _latest is { } latest && latest.AgeOn(clock) <= PiTemperatureLimits.LongestAge ? latest : null;
    }

    /// <summary>Begins a read, unless one is still out, and gives the wait for it.</summary>
    private Task JoinARead()
    {
        lock (_gate)
        {
            // No read begins beside one that hangs. The wait for that one is over, so nobody waits for it again.
            if (_lastRead.IsCompleted) _lastWait = BeginAsync();

            return _lastWait;
        }
    }

    /// <summary>Begins a read on a thread of its own, and waits for it no longer than its deadline.</summary>
    private async Task BeginAsync()
    {
        // Counted from before the read, however long it takes to get a thread.
        long beganAt = clock.GetTimestamp();
        using var deadline = new CancellationTokenSource(PiTemperatureLimits.ReadDeadline, clock);
        var token = deadline.Token;

        Interlocked.Increment(ref _startedReads);
        _lastRead = Task.Run(() => ReadOnceAsync(beganAt, token), CancellationToken.None);
        await _lastRead.WaitAsync(token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }

    /// <summary>Asks the thermometer once, and keeps what it said if that is a number in time.</summary>
    private async Task ReadOnceAsync(long beganAt, CancellationToken deadline)
    {
        try
        {
            double? answer = await thermometer.ReadCelsiusAsync(deadline);

            // An answer that comes late was given to nobody, so it is told to nobody later either.
            bool isInTime = clock.GetElapsedTime(beganAt) < PiTemperatureLimits.ReadDeadline;
            if (isInTime && answer is { } celsius && ThermometerRange.Includes(Thermometer.PiChip, celsius))
                _latest = new PiTemperature(celsius, beganAt);
        }
        catch (Exception)
        {
            // Given up on, or thrown by a thermometer that shouldn't: no number, whichever it was.
        }
    }
}
