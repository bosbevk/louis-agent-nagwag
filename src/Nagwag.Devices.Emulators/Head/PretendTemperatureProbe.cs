using Nagwag.Devices.Drivers.Motors.Hardware.Temperature;

namespace Nagwag.Devices.Emulators.Head;

/// <summary>
/// The pretend probe on one motor's case. It says the motor is at room temperature until a test shows it another, and a
/// test can make it refuse, fail or hang.
/// </summary>
/// <remarks>
/// Fowler's fake, at the probe's port, so the driver that will watch the real motors' warmth runs over it unchanged.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0001-three-standing-rules.md">decision record 0001: every device tool has a pretend twin, built first</seealso>
public sealed class PretendTemperatureProbe : ITemperatureProbe
{
    private const double RoomCelsius = 25;

    private readonly Lock _gate = new();
    private TemperatureReading _shown = new(RoomCelsius);
    private bool _readsFail;
    private HungCall? _hungRead;
    private int _startedReads;
    private int _answeredReads;
    private int _hanging;

    /// <summary>How many reads it was asked for, one that hangs included.</summary>
    public int StartedReads
    {
        get
        {
            lock (_gate)
                return _startedReads;
        }
    }

    /// <summary>How many reads it has answered, by a temperature, a refusal or a failure.</summary>
    public int AnsweredReads
    {
        get
        {
            lock (_gate)
                return _answeredReads;
        }
    }

    /// <summary>Whether a read hangs in it now.</summary>
    public bool IsHanging
    {
        get
        {
            lock (_gate)
                return _hanging > 0;
        }
    }

    /// <inheritdoc />
    public Task<TemperatureReading> ReadAsync(CancellationToken cancellationToken)
    {
        // Never under the gate, so a test can still look at a probe whose read hangs.
        if (Begin() is { } hung)
        {
            hung.Wait();
            lock (_gate) _hanging--;
        }

        return Task.FromResult(Answer());
    }

    /// <summary>Makes it say this temperature from now on, and answer as it should again.</summary>
    public void Show(double celsius) => Show(new TemperatureReading(celsius));

    /// <summary>Makes it give this fault, and no temperature, from now on.</summary>
    public void Refuse(TemperatureFault fault) => Show(new TemperatureReading(fault));

    /// <summary>
    /// Makes every read throw, as nobody expects of a probe, until it is shown a temperature or a fault.
    /// </summary>
    public void FailReads()
    {
        lock (_gate) _readsFail = true;
    }

    /// <summary>
    /// Makes the next read hold its caller's thread until the test lets it go, whatever its token says, as a wire that
    /// is stuck would.
    /// </summary>
    public HungCall HangRead()
    {
        var hung = new HungCall();
        lock (_gate) _hungRead = hung;

        return hung;
    }

    /// <summary>Makes it answer this from now on.</summary>
    private void Show(TemperatureReading reading)
    {
        lock (_gate) (_shown, _readsFail) = (reading, false);
    }

    /// <summary>Counts one more read, and takes the hang meant for it, so it holds only one.</summary>
    private HungCall? Begin()
    {
        lock (_gate)
        {
            _startedReads++;
            var hung = _hungRead;
            _hungRead = null;
            if (hung is not null) _hanging++;

            return hung;
        }
    }

    /// <summary>Answers one read, with what it was last shown.</summary>
    private TemperatureReading Answer()
    {
        lock (_gate)
        {
            _answeredReads++;
            return _readsFail ? throw new IOException() : _shown;
        }
    }
}
