using Nagwag.Devices.Drivers.Board.Heat.Hardware;
using Nagwag.Devices.Emulators.Head;

namespace Nagwag.Devices.Emulators.Board;

/// <summary>
/// The thermometer in the Pi's chip, with no Pi. It says 50 °C until a test shows it another temperature, and a test
/// can make it refuse, fail or hang.
/// </summary>
/// <remarks>
/// Fowler's fake, at the thermometer's port, so the reader that stands over the real one runs over it unchanged. It
/// gives any number it is shown, one that no Pi can have too, since refusing that is the reader's work.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0001-three-standing-rules.md">decision record 0001: every device tool has a pretend twin, built first</seealso>
public sealed class PretendPiThermometer : IPiThermometer
{
    private const double AtWorkCelsius = 50;

    private readonly Lock _gate = new();
    private double? _shown = AtWorkCelsius;
    private bool _readsFail;
    private HungCall? _hungRead;
    private int _startedReads;
    private int _answeredReads;

    /// <summary>How many reads it was asked for, one that hangs included.</summary>
    public int StartedReads
    {
        get
        {
            lock (_gate)
                return _startedReads;
        }
    }

    /// <summary>How many reads it has answered, by a temperature, by none or by a failure.</summary>
    public int AnsweredReads
    {
        get
        {
            lock (_gate)
                return _answeredReads;
        }
    }

    /// <inheritdoc />
    public Task<double?> ReadCelsiusAsync(CancellationToken cancellationToken)
    {
        // Not under the gate, so a test can still show it another temperature while a read hangs.
        Begin()?.Wait();

        return Task.FromResult(Answer());
    }

    /// <summary>Makes it say this temperature from now on, and answer as it should again.</summary>
    public void Show(double celsius) => AnswerFromNowOn(celsius);

    /// <summary>Makes it give no temperature from now on, as one that can't be read does.</summary>
    public void Refuse() => AnswerFromNowOn(null);

    /// <summary>Makes every read throw, as nobody expects of it, until it is shown a temperature or refuses.</summary>
    public void FailReads()
    {
        lock (_gate) _readsFail = true;
    }

    /// <summary>
    /// Makes the next read hold its caller's thread until the test lets it go, whatever its token says, as one that is
    /// stuck in the kernel would.
    /// </summary>
    public HungCall HangRead()
    {
        var hung = new HungCall();
        lock (_gate) _hungRead = hung;

        return hung;
    }

    /// <summary>Makes it give this temperature, or none, from now on.</summary>
    private void AnswerFromNowOn(double? celsius)
    {
        lock (_gate) (_shown, _readsFail) = (celsius, false);
    }

    /// <summary>Counts one more read, and takes the hang meant for it, so it holds only one.</summary>
    private HungCall? Begin()
    {
        lock (_gate)
        {
            _startedReads++;
            var hung = _hungRead;
            _hungRead = null;

            return hung;
        }
    }

    /// <summary>Answers one read, with what it was last shown.</summary>
    private double? Answer()
    {
        lock (_gate)
        {
            _answeredReads++;
            return _readsFail ? throw new IOException() : _shown;
        }
    }
}
