using Nagwag.Devices.Drivers.InfraredLights.History.Trips;
using Nagwag.Devices.Drivers.InfraredLights.Loop;
using Nagwag.Devices.Drivers.InfraredLights.Notes;

namespace Nagwag.Devices.Drivers.InfraredLights.History;

/// <summary>
/// What the lights' protection keeps across a restart, saved whole each time: the generation recommissioning gave it,
/// whether the lights may be on, the latches and lockout that hold, and the trips still inside their window.
/// </summary>
/// <param name="Generation">Which recommissioning made this history, from 1 at installation.</param>
/// <param name="MayBeOn">The write-ahead marker: set before the lights go on, cleared once they are proved off.</param>
/// <param name="Lockout">The lockout that holds until a person recommissions, if any.</param>
/// <param name="OverCurrentLatched">An over-current trip that holds until the next qualification.</param>
/// <param name="RunningTime">How long the safety loop had watched, as of this save.</param>
/// <param name="Trips">The trips inside their window, each at the running time it happened.</param>
public sealed record ProtectionHistory(
    int Generation,
    bool MayBeOn,
    ProtectionCause? Lockout,
    bool OverCurrentLatched,
    RunningTime RunningTime,
    IReadOnlyList<TripRecord> Trips)
{
    /// <summary>The history installation makes: the first generation, off, and nothing held.</summary>
    public static ProtectionHistory Installed { get; } =
        new(1, MayBeOn: false, Lockout: null, OverCurrentLatched: false, new RunningTime(), Trips: []);

    /// <summary>
    /// This history with one more trip, at its running time, and without the trips that have left the window since.
    /// </summary>
    public ProtectionHistory WithTrip(TripRecord trip, TimeSpan window) =>
        this with
        {
            RunningTime = trip.At,
            Trips = [.. Trips.Where(kept => trip.At.Holds(kept.At, window)), trip]
        };

    /// <summary>How many trips of this kind are held.</summary>
    public int CountOf(TripKind kind) => Trips.Count(trip => trip.Kind == kind);
}
