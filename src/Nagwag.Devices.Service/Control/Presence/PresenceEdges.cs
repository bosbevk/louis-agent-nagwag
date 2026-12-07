using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Control.Presence;

/// <summary>
/// Turns the trusted halves of the presence sensors' readings into the changes the camera's states hear, taking an
/// unknown as neither presence nor absence. Each change is said once in a state: someone sensed, or in the zone, at
/// the first reading that shows it, and gone or left once the window has passed with nobody there by the radar.
/// </summary>
/// <remarks>
/// Edge detection with a debounce, re-armed in every state. A reading every half second would say the same thing
/// many times over, so only a change is said; and a new state, which may have missed what was said before it, hears
/// it again. The window counts from the latest of the last sighting, the state's own start, the last reading
/// nothing counted in and the last reading after a gap no reading covered, so a single reading past the zone, a slow
/// first sample, a read that hung or a stretch of no evidence never ends a visit early: unknown is not absence.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public sealed class PresenceEdges(ControllerOptions options)
{
    // How many sample periods may pass between two readings, one missed sample allowed, before the time between
    // them counts as unknown.
    private const int SamplesAGapMaySpan = 2;

    private readonly Edge _presence = new(PresenceChange.Sensed, PresenceChange.Gone);
    private readonly Edge _zone = new(PresenceChange.InZone, PresenceChange.Left);
    private long _generation;

    /// <summary>
    /// The changes this reading makes, its untrusted halves already left out, taken in the state this ticket names, at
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

        // Each says a sighting at once, and an absence only once the window has passed with readings all through it:
        // a reading later than one missed sample means a stretch no reading covered.
        var window = options.CorroborationWindow;
        var longestGap = options.PresenceSamplePeriod * SamplesAGapMaySpan;
        PresenceChange?[] said =
        [
            _presence.Read(Sensed(reading), now, window, longestGap),
            _zone.Read(InZone(reading), now, window, longestGap)
        ];
        return [.. said.Where(change => change is not null).Select(change => change!.Value)];
    }

    /// <summary>
    /// Someone sensed by either half that counts, and nobody only by a radar that counts, with every half that counts
    /// agreeing. The heat sensor feels only movement, so on its own its nobody is unknown: someone may stand still.
    /// </summary>
    private static Evidence Sensed(PresenceReply reading) => (reading.Radar, reading.Heat) switch
    {
        ({ Detected: true }, _) or (_, { Detected: true }) => Evidence.Seen,
        (null, _) => Evidence.Unknown,
        _ => Evidence.NotSeen
    };

    /// <summary>
    /// The zone by the radar, which alone knows how far someone is; with the radar left out, nothing is said of it.
    /// </summary>
    private Evidence InZone(PresenceReply reading) => reading.Radar switch
    {
        { Detected: true } radar when radar.Metres <= options.InteractionDistanceMetres => Evidence.Seen,
        not null => Evidence.NotSeen,
        null => Evidence.Unknown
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
        private DateTimeOffset _lastRead;
        private bool _risen;
        private bool _fallen;

        /// <summary>Forgets what was said, as a new state begins at this time.</summary>
        public void Rearm(DateTimeOffset since)
        {
            _missingSince = since;
            _lastRead = since;
            _risen = false;
            _fallen = false;
        }

        /// <summary>The change this reading makes to the condition, if it makes one.</summary>
        public PresenceChange? Read(Evidence evidence, DateTimeOffset now, TimeSpan window, TimeSpan longestGap)
        {
            var gap = now - _lastRead;
            _lastRead = now;

            // A sighting counts at once, however late its reading came.
            if (evidence == Evidence.Seen)
            {
                _missingSince = now;
                return Said(ref _risen, rises);
            }

            // Unknown is not absence: a time when nothing counted, or a gap no reading covered, can't be counted as
            // nobody there, so the window starts again.
            if (evidence == Evidence.Unknown || gap > longestGap)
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
