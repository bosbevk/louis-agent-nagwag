using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Control.Presence;

/// <summary>
/// Turns the trusted halves of the presence sensors' readings into the changes the camera's states hear, taking an
/// unknown as neither presence nor absence. In a state, someone sensed is said once for each visit and gone at most
/// once for each, in the zone and left at most once in all.
/// </summary>
/// <remarks>
/// Edge detection with a debounce, re-armed in every state. A reading every half second would say the same thing
/// many times over, so only a change is said; and a new state, which may have missed what was said before it, hears
/// it again. A visit is a session window: quiet closes it, a fresh look of the camera does, leaving the door does once
/// the board has confirmed anybody, and where quiet can't be proved a time limit does, or people who follow each other
/// would be one visit without end. The quiet counts from whichever came last: a sighting, the state's own start, a
/// reading nothing counted in, or one after a gap no reading covered. A clock set back takes nothing off that quiet. So
/// one reading past the zone never says gone early, nor does a read that hung, unless the clock went back far enough to
/// hide it: unknown is not absence.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public sealed class PresenceEdges(ControllerOptions options)
{
    // How long after somebody was last written down the next sighting may be a new visit, though nobody was said to be
    // gone. It is no setting, since a longer time would make the camera notice less.
    private static readonly TimeSpan NewVisitAfter = TimeSpan.FromMinutes(2);

    private readonly Edge _presence = new(PresenceChange.Sensed, PresenceChange.Gone, NewVisitAfter);
    private readonly Edge _zone = new(PresenceChange.InZone, PresenceChange.Left, newVisitAfter: null);
    private long _generation;
    private long _look;

    /// <summary>
    /// The number of the visit, which goes up with each new one and never only because the state changed.
    /// </summary>
    public long Visit => _presence.Visits;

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

        // Whoever is sighted after the camera began to look afresh is a new visit.
        if (ticket.Look != _look)
        {
            _look = ticket.Look;
            _presence.EndVisit();
        }

        // Whether somebody said again in this state is written down as an event again. Only the table knows that.
        var again = StateInput.PresenceSensed(isNewVisit: false);
        var writesRepeats = TransitionTable.TryFind(ticket.State, again, out _);

        // Each says a sighting at once, and an absence only once the window has passed with readings all through it:
        // a reading later than one missed sample means a stretch no reading covered.
        var window = options.CorroborationWindow;
        var longestGap = options.LongestReadingGap;
        var wasClose = _zone.IsGoingOn;
        PresenceChange?[] said =
        [
            _presence.Read(Sensed(reading), now, window, longestGap, writesRepeats),
            _zone.Read(InZone(reading), now, window, longestGap, writesRepeats: false)
        ];

        // Whoever was at the door has left it, so whoever is in view at the next reading is a new visit. It is asked
        // after the reads: a visitor who leaves in Interaction has one event for it, not two.
        if (ticket.HasConfirmed && wasClose && !_zone.IsGoingOn)
            _presence.EndVisit();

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
    /// The zone by the radar, which alone knows how far someone is; with the radar left out, or sensing someone at no
    /// distance it measured, nothing is said of it.
    /// </summary>
    private Evidence InZone(PresenceReply reading) => reading.Radar switch
    {
        { Detected: true, Metres: null } => Evidence.Unknown,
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

    /// <summary>
    /// One condition read over time: whether it was said, and since when it has been missing. A new visit in the same
    /// state lets it rise and fall again, by this time where its fall can't be said, or never when no time is given.
    /// </summary>
    private sealed class Edge(PresenceChange rises, PresenceChange falls, TimeSpan? newVisitAfter)
    {
        private DateTimeOffset _lastSeen;
        private DateTimeOffset _lastWritten;
        private DateTimeOffset _quietSince;
        private DateTimeOffset _readAt;
        private DateTimeOffset _missingSince;
        private DateTimeOffset _lastRead;
        private bool _over = true; // nobody has come yet
        private bool _risen;
        private bool _fallen;

        /// <summary>How many visits there were, the one now the last of them.</summary>
        public long Visits { get; private set; }

        /// <summary>Whether somebody came and hasn't been away for a whole window since.</summary>
        public bool IsGoingOn => !_over;

        /// <summary>Whoever is sighted next is a new visit.</summary>
        public void EndVisit() => _over = true;

        /// <summary>
        /// Forgets what was said, as a new state begins at this time. The visit and its own quiet go on.
        /// </summary>
        public void Rearm(DateTimeOffset since)
        {
            _missingSince = since;
            _lastRead = since;
            _risen = false;
            _fallen = false;
        }

        /// <summary>
        /// The change this reading makes to the condition, if it makes one, in a state that writes a visit's repeat
        /// down or doesn't.
        /// </summary>
        public PresenceChange? Read(
            Evidence evidence, DateTimeOffset now, TimeSpan window, TimeSpan longestGap, bool writesRepeats)
        {
            var gap = now - _lastRead;
            _lastRead = now;
            var unread = now - _readAt;
            _readAt = now;

            // The clock was set back, so nothing tells how long ago anyone was sighted or written down: the next
            // sighting is a new visit. The quiet so far keeps its length: it moves back with the clock. The visit's own
            // times are held against the last reading, whatever the state, since a new state's start, taken after the
            // clock was set back, would hide it.
            if (gap < TimeSpan.Zero)
                _missingSince += gap;
            if (unread < TimeSpan.Zero)
            {
                _lastSeen = default;
                _lastWritten = default;
                _quietSince += unread;
            }

            // The visit is over after a window in which every reading counted and showed nobody, through a change of
            // state too: unknown and a stretch no reading covered are not quiet.
            if (evidence != Evidence.NotSeen || unread > longestGap)
                _quietSince = now;
            else if (now - _quietSince >= window)
                _over = true;

            // A sighting counts at once, however late its reading came.
            if (evidence == Evidence.Seen)
            {
                var isNew = IsNewVisit(now, window);
                if (isNew)
                {
                    Visits++;
                    _risen = false;
                    _fallen = false;
                }

                // The time starts again with a new visit, and with a repeat only where the state writes it down. Any
                // other repeat leaves it alone, or a new state would put off whoever comes next.
                if (isNew || (!_risen && writesRepeats))
                    _lastWritten = now;

                _over = false;
                _lastSeen = now;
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

            if (now - _missingSince < window)
                return null;

            _over = true;
            return Said(ref _fallen, falls);
        }

        /// <summary>
        /// Whether a sighting now begins a new visit: the last one is over, or time ended it.
        /// </summary>
        private bool IsNewVisit(DateTimeOffset now, TimeSpan window)
        {
            if (newVisitAfter is not { } longest)
                return false;
            if (_over)
                return true;

            // A stretch that couldn't be read never says gone, but it may not hide who comes after it. So time counts
            // from when somebody was last written down, which steady sightings can't put off, and only somebody who was
            // out of view for a while is new, never one who just stays.
            var sinceSeen = now - _lastSeen;
            return now - _lastWritten >= longest && (sinceSeen >= window || sinceSeen >= longest);
        }

        /// <summary>The change when it wasn't said yet, and nothing when it was.</summary>
        private static PresenceChange? Said(ref bool alreadySaid, PresenceChange change)
        {
            if (alreadySaid)
                return null;

            alreadySaid = true;
            return change;
        }
    }
}
