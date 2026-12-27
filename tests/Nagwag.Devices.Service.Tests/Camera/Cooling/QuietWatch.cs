using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Board.Heat.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat.Power;
using Nagwag.Devices.Drivers.Camera.Heat.Watch;
using Nagwag.Testing.Clocks;

namespace Nagwag.Devices.Service.Tests.Camera.Cooling;

/// <summary>
/// The real heat watch, stuck in a round until the driver stops it. It has said that its first round is over, so a
/// start waits for nothing. Otherwise it tells the camera's heat nothing and sets no timer on the test's clock, and the
/// test goes round for it when the heat is to hear more.
/// </summary>
internal static class QuietWatch
{
    /// <summary>One such watch over this heat, which has just heard the end of a round.</summary>
    public static HeatWatch BuildOver(CameraHeat heat)
    {
        heat.HearOfARoundsEnd();
        var clock = new SilentClock();
        var silence = new Silence(clock.BeatLetGo);
        return new HeatWatch(heat, new PiTemperatureReader(silence, clock), silence, clock);
    }

    /// <summary>A thermometer and a switch that give no answer until the watch over them ends, and then none.</summary>
    private sealed class Silence(Task ended) : IPiThermometer, ICameraPower
    {
        /// <inheritdoc />
        public async Task<double?> ReadCelsiusAsync(CancellationToken cancellationToken)
        {
            await ended;
            return null;
        }

        /// <inheritdoc />
        public async Task<CameraPowerStatus> ReadStatusAsync(CancellationToken cancellationToken)
        {
            await ended;
            return CameraPowerStatus.NotKnown;
        }
    }
}
