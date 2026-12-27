using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Camera.Heat;

namespace Nagwag.Devices.Service.Tests.Camera.Cooling.Rigs;

/// <summary>
/// A Pi that stays cool, told to the camera's heat now and at every round its watch would go, for a driver put together
/// by hand over a watch that tells nothing. It makes one timer on the test's clock.
/// </summary>
internal sealed class CoolPi : IDisposable
{
    private readonly CameraHeat _heat;
    private readonly TimeProvider _clock;

    // Kept only to be kept: the fake clock lets go of a timer nobody holds, and the rounds would then stop.
    private readonly ITimer _rounds;

    /// <summary>A Pi that this heat has just heard of, and hears of from now on.</summary>
    public CoolPi(CameraHeat heat, TimeProvider clock)
    {
        (_heat, _clock) = (heat, clock);
        GoRound();
        _rounds = clock.CreateTimer(_ => GoRound(), null, HeatLimits.WatchPeriod, HeatLimits.WatchPeriod);
    }

    /// <summary>Ends the rounds.</summary>
    public void Dispose() => _rounds.Dispose();

    /// <summary>Goes through one round of the watch, which reads the Pi as cool.</summary>
    private void GoRound()
    {
        _heat.JudgePi(new PiTemperature(Celsius: 40, _clock.GetTimestamp()));
        _heat.HearOfARoundsEnd();
    }
}
