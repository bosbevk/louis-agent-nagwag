using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Control.Presence;

/// <summary>
/// Turns the presence sensors' readings, only the halves whose sensor is ok, into the changes the camera's states
/// hear. Someone sensed, or in the zone, is said once in a state, at its first reading that shows it; gone and left
/// are said once, when the corroboration window has passed with nobody there by every half that counts.
/// </summary>
/// <remarks>
/// Edge detection with a debounce, re-armed in every state. A reading every half second would say the same thing
/// many times over, so only a change is said; and a new state, which may have missed what was said before it, hears
/// it again. The window counts from the latest of the last sighting, the state's own start and the last reading
/// nothing counted in, so a single reading past the zone, a slow first sample or a stretch of no evidence never ends
/// a visit early: unknown is not absence.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public sealed class PresenceEdges(ControllerOptions options)
{
    private readonly Edge _presence = new(PresenceChange.Sensed, PresenceChange.Gone);
    private readonly Edge _zone = new(PresenceChange.InZone, PresenceChange.Left);
    private long _generation;

    /// <summary>
    /// The changes this reading makes, its failed halves already left out, taken in the state this ticket names, at
    /// this time.
    /// </summary>
    public IReadOnlyList<PresenceChange> Observe(StateTicket ticket, DateTimeOffset now, PresenceReply reading)
    {
        // A new state hears everything again, its window counted from when it began.
        if (ticket.Generation != _generation)
        {
            _generation = ticket.Generation;
            _presence.Rearm(ticket.Since);
            _zone.Rearm(ticket.Since);
        }

        // Each says a sighting at once, and an absence only once the window has passed.
        var window = options.CorroborationWindow;
        PresenceChange?[] said =
        [
            _presence.Read(Sensed(reading), now, window),
            _zone.Read(InZone(reading), now, window)
        ];
        return [.. said.Where(change => change is not null).Select(change => change!.Value)];
    }

    /// <summary>
    /// Someone sensed by either half that counts, nobody by every half that counts, and unknown when no half counts.
    /// </summary>
    private static Evidence Sensed(PresenceReply reading) => (reading.Radar, reading.Heat) switch
    {
        (null, null) => Evidence.Unknown,
        ({ Detected: true }, _) or (_, { Detected: true }) => Evidence.Seen,
        _ => Evidence.NotSeen
    };

    /// <summary>
    /// The zone by the radar, which alone knows how far someone is. With the radar left out, a heat sensor that feels
    /// nobody says nobody is in it, and warmth, or nothing that counts, says nothing of it.
    /// </summary>
    private Evidence InZone(PresenceReply reading) => (reading.Radar, reading.Heat) switch
    {
        ({ Detected: true } radar, _) when radar.Metres <= options.InteractionDistanceMetres => Evidence.Seen,
        (not null, _) => Evidence.NotSeen,
        (null, { Detected: false }) => Evidence.NotSeen,
        _ => Evidence.Unknown
    };

    /// <summary>What the halves that count say of a condition.</summary>
    private enum Evidence
    {
        /// <summary>A half that counts shows it.</summary>
        Seen,

        /// <summary>Every half that counts says it isn't so.</summary>
        NotSeen,

        /// <summary>No half that counts can say.</summary>
        Unknown
    }

    /// <summary>One condition read over time: whether it was said, and since when it has been missing.</summary>
    private sealed class Edge(PresenceChange rises, PresenceChange falls)
    {
        private DateTimeOffset _missingSince;
        private bool _risen;
        private bool _fallen;

        /// <summary>Forgets what was said, as a new state begins at this time.</summary>
        public void Rearm(DateTimeOffset since)
        {
            _missingSince = since;
            _risen = false;
            _fallen = false;
        }

        /// <summary>The change this reading makes to the condition, if it makes one.</summary>
        public PresenceChange? Read(Evidence evidence, DateTimeOffset now, TimeSpan window)
        {
            if (evidence == Evidence.Seen)
            {
                _missingSince = now;
                return Said(ref _risen, rises);
            }

            // Unknown is not absence: a time when nothing counted can't be counted as nobody there, so the window
            // starts again.
            if (evidence == Evidence.Unknown)
            {
                _missingSince = now;
                return null;
            }

            return now - _missingSince >= window ? Said(ref _fallen, falls) : null;
        }

        /// <summary>The change, the first time it is said in a state, and nothing after.</summary>
        private static PresenceChange? Said(ref bool alreadySaid, PresenceChange change)
        {
            if (alreadySaid)
                return null;

            alreadySaid = true;
            return change;
        }
    }
}
