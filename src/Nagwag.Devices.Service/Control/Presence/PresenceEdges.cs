using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Control.Presence;

/// <summary>
/// Turns the presence sensors' readings into the changes the camera's states hear. Someone sensed, or in the zone,
/// is said once in a state, at its first reading that shows it; gone and left are said once, when the corroboration
/// window has passed with no sighting.
/// </summary>
/// <remarks>
/// Edge detection with a debounce, re-armed in every state. A reading every half second would say the same thing
/// many times over, so only a change is said; and a new state, which may have missed what was said before it, hears
/// it again. The window counts from the later of the last sighting and the state's own start, so a single reading
/// past the zone, or a slow first sample, never ends a visit early.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public sealed class PresenceEdges(ControllerOptions options)
{
    private readonly Edge _presence = new(PresenceChange.Sensed, PresenceChange.Gone);
    private readonly Edge _zone = new(PresenceChange.InZone, PresenceChange.Left);
    private long _generation;

    /// <summary>The changes this reading makes, taken in the state this ticket names, at this time.</summary>
    public IReadOnlyList<PresenceChange> Observe(StateTicket ticket, DateTimeOffset now, PresenceReading reading)
    {
        // A new state hears everything again, its window counted from when it began.
        if (ticket.Generation != _generation)
        {
            _generation = ticket.Generation;
            _presence.Rearm(ticket.Since);
            _zone.Rearm(ticket.Since);
        }

        var sensed = reading.Radar.Detected || reading.Heat.Detected;
        var inZone = reading.Radar.Detected && reading.Radar.Metres <= options.InteractionDistanceMetres;

        // Each says a sighting at once, and an absence only once the window has passed.
        var window = options.CorroborationWindow;
        PresenceChange?[] said = [_presence.Read(sensed, now, window), _zone.Read(inZone, now, window)];
        return [.. said.Where(change => change is not null).Select(change => change!.Value)];
    }

    /// <summary>One condition read over time: whether it was said, and when it was last seen.</summary>
    private sealed class Edge(PresenceChange rises, PresenceChange falls)
    {
        private DateTimeOffset _lastSeen;
        private bool _risen;
        private bool _fallen;

        /// <summary>Forgets what was said, as a new state begins at this time.</summary>
        public void Rearm(DateTimeOffset since)
        {
            _lastSeen = since;
            _risen = false;
            _fallen = false;
        }

        /// <summary>The change this reading makes to the condition, if it makes one.</summary>
        public PresenceChange? Read(bool seen, DateTimeOffset now, TimeSpan window)
        {
            if (seen)
            {
                _lastSeen = now;
                return Said(ref _risen, rises);
            }

            return now - _lastSeen >= window ? Said(ref _fallen, falls) : null;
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
