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
    private readonly PretendHealth _health = new([.. IPresenceSensor.Parts]);
    private PresenceReading _reading = Nothing;

    /// <summary>Its radar reaches 5 metres, the farthest Hi-Link declares the real LD2410C senses.</summary>
    /// <seealso href="https://www.hlktech.net/index.php?id=1095">Hi-Link, the HLK-LD2410C's page: the farthest sensing distance can reach 5 meters</seealso>
    public double RadarReachMetres => 5.0;

    /// <summary>
    /// Makes the sensors read this from now on. A radar that sees no one can't give a distance, so that reading is
    /// refused; someone at no distance it measured is taken. It counts the heat sensor's movements itself, one for each
    /// yes that follows a no.
    /// </summary>
    public void Sense(PresenceReading reading)
    {
        if (reading.Radar is { Detected: false, Metres: > 0 })
            throw new ArgumentException(null, nameof(reading));

        lock (_gate)
        {
            var isNew = reading.Heat.Detected && !_reading.Heat.Detected;
            _reading = reading with { HeatMovements = _reading.HeatMovements + (isNew ? 1 : 0) };
        }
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
