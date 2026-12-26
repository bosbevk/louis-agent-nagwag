using Nagwag.Devices.Drivers.Adc;
using Nagwag.Devices.Drivers.Motors.Hardware;

namespace Nagwag.Devices.Emulators.Head;

/// <summary>
/// One pretend motor of the head, with its angle wire: it turns to where its pulse stands for as the test's clock
/// moves, and stays put with no pulse. A test can put it behind the pretend switch, freeze or jam it, turn it by hand,
/// make it start late, miss, drift or sag, make its wire wander, stick or be wrong once, and hang or fail its calls.
/// </summary>
/// <remarks>
/// Fowler's fake, at the motor's two ports, so the driver that will turn the real head runs over it unchanged. One is
/// made for each axis, on that axis's own calibration.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0001-three-standing-rules.md">decision record 0001: every device tool has a pretend twin, built first</seealso>
public sealed class PretendServo(TimeProvider clock, MotorCalibration calibration, double restDegrees)
    : IPulseOutput, IVoltageInput
{
    /// <summary>What the angle wire reads while the motor has no power: near nothing, and still a real angle.</summary>
    private const double NoPowerVolts = 0.02;

    private readonly Lock _gate = new();
    private readonly PretendShaft _shaft = new(clock, calibration, restDegrees);
    private readonly List<PulseWidth> _writes = [];
    private PulseWidth? _pulse;
    private int _stops;
    private int _answeredReads;
    private bool _readsFail;
    private bool _writesFail;
    private bool _pulsesFail;
    private double _wanderDegrees;
    private bool _isAstray;
    private double? _stuckVolts;
    private double? _misreadDegrees;
    private HungCall? _hungRead;
    private HungCall? _hungWrite;
    private PretendSupplySwitch? _supply;
    private TimeSpan _wireWakesAfter;

    /// <summary>Where the motor really stands, in the head's degrees from home, whatever its wire says.</summary>
    public double Degrees
    {
        get
        {
            lock (_gate)
            {
                _shaft.Turn(_pulse);
                return _shaft.Degrees;
            }
        }
    }

    /// <summary>The pulse the motor has now, or none.</summary>
    public PulseWidth? Pulse
    {
        get
        {
            lock (_gate)
                return _pulse;
        }
    }

    /// <summary>Every pulse it was sent, in order, one that failed included.</summary>
    public IReadOnlyList<PulseWidth> Writes
    {
        get
        {
            lock (_gate)
                return [.. _writes];
        }
    }

    /// <summary>How many times it was told to stop, one that failed included.</summary>
    public int Stops
    {
        get
        {
            lock (_gate)
                return _stops;
        }
    }

    /// <summary>How many reads it has answered, by volts or by a refusal.</summary>
    public int AnsweredReads
    {
        get
        {
            lock (_gate)
                return _answeredReads;
        }
    }

    /// <inheritdoc />
    public void SendPulse(PulseWidth width)
    {
        lock (_gate) _writes.Add(width);
        Follow(width);
    }

    /// <inheritdoc />
    public void StopPulse()
    {
        lock (_gate) _stops++;
        Follow(null);
    }

    /// <inheritdoc />
    public async Task<double> ReadVoltsAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (Take(ref _hungRead) is { } hung) await hung.WaitAsync();

        return Answer();
    }

    /// <summary>
    /// Puts the motor behind this switch from now on. With no power it follows no pulse, and its wire reads near 0 V
    /// until this long after the power is back.
    /// </summary>
    public void TakePowerFrom(PretendSupplySwitch supply, TimeSpan wireWakesAfter = default) => Change(() =>
    {
        _shaft.TakePowerFrom(supply);
        (_supply, _wireWakesAfter) = (supply, wireWakesAfter);
    });

    /// <summary>Holds the motor where it stands, whatever its pulse asks, until it is mended.</summary>
    public void Freeze() => Change(_shaft.Freeze);

    /// <summary>
    /// Makes every second reading this many degrees off, while the motor itself stands still, until it is mended.
    /// </summary>
    public void Wander(double degrees) => Change(() => (_wanderDegrees, _isAstray) = (degrees, false));

    /// <summary>
    /// Makes every reading give these volts, whatever the motor itself does, until it is mended.
    /// </summary>
    public void StickWireAt(double volts) => Change(() => _stuckVolts = volts);

    /// <summary>Makes the motor come to rest this many degrees from its pulse's angle, until it is mended.</summary>
    public void LandOffBy(double degrees) => Change(() => _shaft.LandOffBy(degrees));

    /// <summary>
    /// Makes the motor come to rest this many degrees further from its pulse's angle at each new pulse from now on,
    /// until it is mended.
    /// </summary>
    public void DriftBy(double degrees) => Change(() => _shaft.DriftBy(degrees));

    /// <summary>
    /// Makes the motor come to a stop at this one angle, whatever its pulse asks, until it is mended. A motor that is
    /// already driven moves there at once, even against its own pulse.
    /// </summary>
    public void JamAt(double degrees) => Change(() => _shaft.JamAt(degrees));

    /// <summary>
    /// Turns the motor to this angle at once, as a hand would, and keeps it there, pulse or no pulse, until it is
    /// mended.
    /// </summary>
    public void TurnByHandTo(double degrees) => Change(() => _shaft.TurnByHandTo(degrees));

    /// <summary>
    /// Makes the motor turn by itself at this many degrees a second while it has no pulse, until it is mended.
    /// </summary>
    public void SagWhenLimpBy(double degreesPerSecond) => Change(() => _shaft.SagWhenLimpBy(degreesPerSecond));

    /// <summary>
    /// Makes the motor wait this long after each new pulse before it starts to turn, until it is mended.
    /// </summary>
    public void StartLateBy(TimeSpan delay) => Change(() => _shaft.StartLateBy(delay));

    /// <summary>
    /// Makes the next reading say this angle, wherever the motor stands, and the readings after it true ones.
    /// </summary>
    public void MisreadOnceAs(double degrees) => Change(() => _misreadDegrees = degrees);

    /// <summary>Makes every read of the angle wire fail, until it is mended.</summary>
    public void FailReads() => Change(() => _readsFail = true);

    /// <summary>Makes every pulse and every stop fail and leave the pulse as it was, until it is mended.</summary>
    public void FailWrites() => Change(() => _writesFail = true);

    /// <summary>
    /// Makes every pulse fail and leave the old one as it was, while a stop still works, until it is mended.
    /// </summary>
    public void FailPulses() => Change(() => _pulsesFail = true);

    /// <summary>
    /// Makes the motor and its wire work as they should again. A call that hangs still waits for its test.
    /// </summary>
    public void Mend() => Change(() =>
    {
        _shaft.Mend();
        _readsFail = _writesFail = _pulsesFail = false;
        _wanderDegrees = 0;
        _stuckVolts = _misreadDegrees = null;
    });

    /// <summary>
    /// Makes the next read hang until the test lets it go. It ignores its caller's token, as a stuck bus would.
    /// </summary>
    public HungCall HangRead()
    {
        var hung = new HungCall();
        Change(() => _hungRead = hung);

        return hung;
    }

    /// <summary>
    /// Makes the next call to its pulse, a stop too, block its caller's thread until the test lets it go.
    /// </summary>
    public HungCall HangWrite()
    {
        var hung = new HungCall();
        Change(() => _hungWrite = hung);

        return hung;
    }

    /// <summary>Whether its wire says nothing yet, for want of power now or a moment ago.</summary>
    private bool IsWireAsleep =>
        _supply is { } supply && !(supply.PoweredFor is { } powered && powered >= _wireWakesAfter);

    /// <summary>Changes how the motor behaves from this moment, and not before it.</summary>
    private void Change(Action change)
    {
        lock (_gate)
        {
            _shaft.Turn(_pulse);
            change();
        }
    }

    /// <summary>Gives the motor this pulse, or none, unless its writes fail or, for a while, hang.</summary>
    private void Follow(PulseWidth? pulse)
    {
        // Never under the gate, so a test can still look at a motor whose call hangs.
        Take(ref _hungWrite)?.Wait();

        lock (_gate)
        {
            if (_writesFail || (_pulsesFail && pulse is not null)) throw new IOException();

            // It turned by its old pulse until this moment.
            _shaft.Turn(_pulse);
            _shaft.TakeAPulse(isNew: pulse is not null && pulse != _pulse);
            _pulse = pulse;
        }
    }

    /// <summary>Takes the hang meant for the next call, so it holds only one.</summary>
    private HungCall? Take(ref HungCall? waiting)
    {
        lock (_gate)
        {
            var hung = waiting;
            waiting = null;

            return hung;
        }
    }

    /// <summary>Answers one read, with the volts of where the wire says the motor stands, or a refusal.</summary>
    private double Answer()
    {
        lock (_gate)
        {
            _shaft.Turn(_pulse);
            _answeredReads++;
            if (_readsFail) throw new IOException();
            if (_stuckVolts is { } stuck) return stuck;
            if (IsWireAsleep) return NoPowerVolts;
            if (_misreadDegrees is { } misread)
            {
                _misreadDegrees = null;
                return calibration.VoltsAt(misread);
            }

            double astray = _isAstray ? _wanderDegrees : 0;
            _isAstray = !_isAstray;

            return calibration.VoltsAt(_shaft.Degrees + astray);
        }
    }
}
