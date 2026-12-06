using Nagwag.Devices.Contract.Presence;

namespace Nagwag.Devices.Emulators.Presence;

/// <summary>
/// A radar and a heat sensor with no hardware behind them. They sense nothing until a test says what they sense,
/// then answer just that.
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
    private PresenceReading _reading = Nothing;

    /// <summary>Makes the sensors read this from now on.</summary>
    public void Sense(PresenceReading reading)
    {
        lock (_gate)
            _reading = reading;
    }

    /// <inheritdoc />
    public Task<PresenceReading> ReadAsync(CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled<PresenceReading>(cancellationToken);

        lock (_gate)
            return Task.FromResult(_reading);
    }
}
