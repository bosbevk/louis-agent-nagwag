using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Emulators.Health;

namespace Nagwag.Devices.Emulators.Presence;

/// <summary>
/// A radar and a heat sensor with no hardware behind them. They sense nothing until a test says what they sense,
/// then answer just that, and each answers its health on its own, ok until a test sets a failure.
/// </summary>
/// <remarks>
/// Fowler's fake: a working object that takes a shortcut, here a reading kept in memory instead of two sensors. It
/// keeps the same contract as the real sensors' drivers, so the tool and its tests are proved before any hardware
/// exists.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0001-three-standing-rules.md">decision record 0001: every device tool has a pretend twin, built first</seealso>
public sealed class PretendPresenceSensor : IPresenceSensor
{
    /// <summary>What it reads before a test says otherwise: nobody, nothing warm.</summary>
    private static readonly PresenceReading Nothing = new(new RadarReading(false, 0), new HeatReading(false));

    private readonly Lock _gate = new();
    private readonly PretendHealth _health = new(DevicePart.Radar, DevicePart.HeatSensor);
    private PresenceReading _reading = Nothing;

    /// <summary>Its radar reaches 5 metres, the most the LD2410C's manual declares for the real one.</summary>
    /// <seealso href="https://www.sudo.is/docs/esphome/components/ld2410/HLK-LD2410C_manual_v1.00.pdf">Hi-Link, the LD2410C manual, sections 1 and 5.2</seealso>
    public double RadarReachMetres => 5.0;

    /// <summary>Makes the sensors read this from now on.</summary>
    public void Sense(PresenceReading reading)
    {
        lock (_gate)
            _reading = reading;
    }

    /// <summary>Makes the radar or the heat sensor answer this health from now on.</summary>
    public void Answer(PartHealth health) => _health.Answer(health);

    /// <inheritdoc />
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        _health.CheckAsync(cancellationToken);

    /// <inheritdoc />
    public Task<PresenceReading> ReadAsync(CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled<PresenceReading>(cancellationToken);

        lock (_gate)
            return Task.FromResult(_reading);
    }
}
