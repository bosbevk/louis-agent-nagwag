using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Drivers.InfraredLights.Hardware;

namespace Nagwag.Devices.Emulators.Lights;

/// <summary>
/// The lights' hardware with no LEDs behind it: a test warms its board, makes it draw current, stops measuring either
/// and measures the current again, holds or fails a call to stand for hardware that won't answer, and asks whether it
/// is lit. Its limits are provisional, reasoned values until the real LED and its driver are measured on the bench.
/// </summary>
/// <remarks>
/// Fowler's fake, at the lights' driver's port: the driver that will run on the farm runs over it unchanged, so its
/// protection is proved before any hardware exists.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0001-three-standing-rules.md">decision record 0001: every device tool has a pretend twin, built first</seealso>
public sealed class PretendLightsHardware : ILightsHardware
{
    private const double DrawWhenLitAmps = 0.5;
    private const double RoomCelsius = 25;

    private readonly Lock _gate = new();
    private readonly Dictionary<LightsCall, HeldCall> _holds = [];
    private readonly HashSet<LightsCall> _failing = [];
    private volatile bool _inhibited;
    private bool _switchedOn;
    private bool _stuckOn;
    private double _leakAmps;
    private double _drawAmps = DrawWhenLitAmps;
    private double _boardCelsius = RoomCelsius;
    private bool _measuresTemperature = true;
    private bool _measuresCurrent = true;

    /// <summary>
    /// The pretend lights' limits, provisional until the real parts are measured; the LED's rating is DSAE2820's
    /// 85 °C.
    /// </summary>
    /// <remarks>
    /// The deadlines fit the stale age with room to spare. The gap the watchdog sees runs from a pass's stamp, taken
    /// before its read, to the next pass's read answering; at its longest, with the lights off and then one on, it is
    /// a read, a dark read-back, the marker's save, a switch and the next read: 3.5 s and the save. Part 7 measures
    /// the real values.
    /// </remarks>
    public static LightsLimits ProvisionalLimits { get; } = new(
        currentLimitAmps: 1.0, darkCurrentAmps: 0.05, heatTripCelsius: 70, clearingCelsius: 55,
        clearingHold: TimeSpan.FromSeconds(60),
        tripsToLockout: 3, tripWindow: TimeSpan.FromHours(24), ledRatingCelsius: 85,
        samplingPeriod: TimeSpan.FromSeconds(1), readDeadline: TimeSpan.FromSeconds(1),
        switchDeadline: TimeSpan.FromMilliseconds(500), staleAge: TimeSpan.FromSeconds(5));

    /// <inheritdoc />
    public LightsLimits Limits => ProvisionalLimits;

    /// <summary>Whether the LEDs give light now: switched on, and not inhibited.</summary>
    public bool IsLit
    {
        get
        {
            lock (_gate)
                return _switchedOn && !_inhibited;
        }
    }

    /// <summary>Whether the inhibit has been asserted.</summary>
    public bool IsInhibited => _inhibited;

    /// <summary>Sets the board's temperature from now on.</summary>
    public void Warm(double celsius)
    {
        lock (_gate)
            _boardCelsius = celsius;
    }

    /// <summary>Sets the current the lights draw while lit from now on.</summary>
    public void Draw(double amps)
    {
        lock (_gate)
            _drawAmps = amps;
    }

    /// <summary>
    /// Sticks the output on from now on, as a shorted switch: off is ignored, and only the inhibit darkens it.
    /// </summary>
    public void StickOn()
    {
        lock (_gate)
        {
            _stuckOn = true;
            _switchedOn = true;
        }
    }

    /// <summary>
    /// Makes current flow as a leak past the switch and past the inhibit: it is read whenever the output isn't lit,
    /// switched off or inhibited, so the inhibit darkens the LEDs but doesn't stop it.
    /// </summary>
    public void Leak(double amps)
    {
        lock (_gate)
            _leakAmps = amps;
    }

    /// <summary>From now on the board's temperature isn't measured.</summary>
    public void StopMeasuringTemperature()
    {
        lock (_gate)
            _measuresTemperature = false;
    }

    /// <summary>From now on the current isn't measured.</summary>
    public void StopMeasuringCurrent()
    {
        lock (_gate)
            _measuresCurrent = false;
    }

    /// <summary>From now on the current is measured again.</summary>
    public void MeasureCurrentAgain()
    {
        lock (_gate)
            _measuresCurrent = true;
    }

    /// <summary>
    /// Makes the next call of this kind wait until the test lets it go; a second hold of a kind before the first is
    /// reached is refused.
    /// </summary>
    public HeldCall Hold(LightsCall call)
    {
        var held = new HeldCall();
        lock (_gate)
        {
            if (_holds.ContainsKey(call))
                throw new InvalidOperationException();
            _holds[call] = held;
        }

        return held;
    }

    /// <summary>Makes the next call of this kind fail, as a bus that didn't answer.</summary>
    public void Fail(LightsCall call)
    {
        lock (_gate)
            _failing.Add(call);
    }

    /// <summary>
    /// Switches the output on or off; a switch asked with a token already cancelled switches nothing, while one held
    /// by a test ignores its token, as stuck hardware would.
    /// </summary>
    public async Task SwitchAsync(LightsOutput output, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await PassAsync(LightsCall.Switch);
        Apply(output);
    }

    /// <inheritdoc />
    public async Task<LightsOutput> ReadOutputAsync(CancellationToken cancellationToken)
    {
        await PassAsync(LightsCall.ReadOutput);
        return IsLit ? LightsOutput.On : LightsOutput.Off;
    }

    /// <inheritdoc />
    public async Task<LightsReading> ReadAsync(CancellationToken cancellationToken)
    {
        await PassAsync(LightsCall.Read);
        return ReadNow();
    }

    /// <inheritdoc />
    public void AssertInhibit() => _inhibited = true;

    /// <summary>Switches the output as a call asked, once it has passed.</summary>
    private void Apply(LightsOutput output)
    {
        lock (_gate)
            _switchedOn = _stuckOn || output == LightsOutput.On;
    }

    /// <summary>
    /// What the board reads at this moment: its draw while it gives light, and any leak while it doesn't, each only
    /// while it is measured.
    /// </summary>
    private LightsReading ReadNow()
    {
        lock (_gate)
        {
            var amps = _switchedOn && !_inhibited ? _drawAmps : _leakAmps;
            var current = _measuresCurrent ? Measurement.Of(amps) : Measurement.NotMeasured;
            var board = _measuresTemperature ? Measurement.Of(_boardCelsius) : Measurement.NotMeasured;
            return new LightsReading(current, board);
        }
    }

    /// <summary>Makes one call: held there if a test asked, then failed if a test asked.</summary>
    private async Task PassAsync(LightsCall call)
    {
        if (TakeHold(call) is { } held)
            await held.WaitAsync();

        if (TakeFailure(call))
            throw new IOException();
    }

    /// <summary>Takes the hold set on this call, so it holds only once.</summary>
    private HeldCall? TakeHold(LightsCall call)
    {
        lock (_gate)
            return _holds.Remove(call, out var held) ? held : null;
    }

    /// <summary>Takes the failure set on this call, so it fails only once.</summary>
    private bool TakeFailure(LightsCall call)
    {
        lock (_gate)
            return _failing.Remove(call);
    }
}
