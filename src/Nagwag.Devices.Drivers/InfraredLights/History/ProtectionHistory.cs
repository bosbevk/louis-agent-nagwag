using Nagwag.Devices.Drivers.InfraredLights.Hardware;
using Nagwag.Devices.Drivers.InfraredLights.History.Trips;
using Nagwag.Devices.Drivers.InfraredLights.Loop;
using Nagwag.Devices.Drivers.InfraredLights.Notes;

namespace Nagwag.Devices.Drivers.InfraredLights.History;

/// <summary>
/// What the lights' protection keeps across a restart, saved whole each time: the generation recommissioning gave it,
/// whether the lights may be on or still cooling, the latches and lockout that hold, and the trips in their window.
/// </summary>
/// <param name="Generation">Which recommissioning made this history, from 1 at installation.</param>
/// <param name="MayBeOn">The write-ahead marker: set before the lights go on, cleared once they are proved off.</param>
/// <param name="CoolingOpen">The board may still be warm from the lights, until a reading below clearing.</param>
/// <param name="Lockout">The lockout that holds until a person recommissions, if any.</param>
/// <param name="OverCurrentLatched">An over-current trip that holds until the next qualification.</param>
/// <param name="HeatLatched">A heat trip that holds until verified cooling and its hold.</param>
/// <param name="RunningTime">How long the safety loop had watched, as of this save.</param>
/// <param name="Trips">The trips inside their window, each at the running time it happened.</param>
/// <param name="Exposure">How hard the LEDs' rating has been pushed, kept for diagnosis only.</param>
public sealed record ProtectionHistory(
    int Generation,
    bool MayBeOn,
    bool CoolingOpen,
    ProtectionCause? Lockout,
    bool OverCurrentLatched,
    bool HeatLatched,
    RunningTime RunningTime,
    IReadOnlyList<TripRecord> Trips,
    ExposureRecord Exposure)
{
    /// <summary>The history installation makes: the first generation, off and cool, and nothing held.</summary>
    public static ProtectionHistory Installed { get; } = new(1, MayBeOn: false, CoolingOpen: false, Lockout: null,
        OverCurrentLatched: false, HeatLatched: false, new RunningTime(), Trips: [], ExposureRecord.None);

    /// <summary>Whether the lights may have heated the board: lit, or not yet seen cool since they were.</summary>
    public bool MayHaveHeated => MayBeOn || CoolingOpen;

    /// <summary>
    /// This history with one more trip latched, at its running time, without the trips that have left the window.
    /// </summary>
    public ProtectionHistory WithTrip(TripRecord trip, TimeSpan window) =>
        this with
        {
            RunningTime = trip.At,
            OverCurrentLatched = OverCurrentLatched || trip.Kind == TripKind.OverCurrent,
            HeatLatched = HeatLatched || trip.Kind == TripKind.Heat,
            Trips = [.. Trips.Where(kept => trip.At.Holds(kept.At, window)), trip]
        };

    /// <summary>
    /// This history once the output is proved off: the marker cleared, and cooling after use open unless the board
    /// already reads below the clearing temperature.
    /// </summary>
    public ProtectionHistory SwitchedOff(Measurement boardCelsius, double clearingCelsius) =>
        this with
        {
            MayBeOn = false,
            CoolingOpen = CoolingOpen || !(boardCelsius.IsMeasured && boardCelsius.IsBelow(clearingCelsius))
        };

    /// <summary>How many trips of this kind are held.</summary>
    public int CountOf(TripKind kind) => Trips.Count(trip => trip.Kind == kind);
}
