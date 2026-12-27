using System.Diagnostics.CodeAnalysis;
using Nagwag.Devices.Contract.State;

namespace Nagwag.Devices.Service.State;

/// <summary>
/// The camera's state now, with its generation and its lease. A change the table allows swaps all three at once, and
/// the lease of the state that ended is cancelled, so what it started stops.
/// </summary>
/// <remarks>
/// A lease, as Fowler's patterns of distributed systems name it: each state holds a token that lives only as long as
/// the state does, so work started under it can't outlive it, and a generation number, which tells a call from an
/// earlier state from one of this state even when both hold a ticket.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public sealed class CameraStates(TimeProvider clock) : IDisposable
{
    private readonly Lock _gate = new();
    private OperatingState _current = OperatingState.Boot;
    private long _generation = 1;
    private CancellationTokenSource _lease = new();
    private DateTimeOffset _since = clock.GetUtcNow();
    private long _look = 1;
    private bool _hasConfirmed;

    /// <summary>The state the camera is in now.</summary>
    public OperatingState Current
    {
        get
        {
            lock (_gate)
                return _current;
        }
    }

    /// <summary>
    /// The ticket of the state now: the state, its generation, its lease and when it began, with the camera's look and
    /// whether the board has confirmed anybody.
    /// </summary>
    public StateTicket Ticket
    {
        get
        {
            lock (_gate)
            {
                return new StateTicket(_generation, _current, _since, _lease.Token, _look)
                {
                    HasConfirmed = _hasConfirmed
                };
            }
        }
    }

    /// <summary>
    /// Begins to look afresh, so whoever is sighted next is a new visit. The state, its generation and its lease stay.
    /// </summary>
    public void LookAfresh()
    {
        lock (_gate)
            _look++;
    }

    /// <summary>Notes that the board has confirmed somebody, for as long as the service runs.</summary>
    public void NoteConfirmed()
    {
        lock (_gate)
            _hasConfirmed = true;
    }

    /// <summary>Changes the state by the row this input takes, if the table has one.</summary>
    public bool TryChange(StateInput input, [NotNullWhen(true)] out Transition? transition)
    {
        CancellationTokenSource ended;
        lock (_gate)
        {
            if (!TransitionTable.TryFind(_current, input, out transition))
                return false;

            // A row that keeps the state keeps its work running, so its generation and its lease stay too.
            if (transition.To == transition.From)
                return true;

            ended = _lease;
            _current = transition.To;
            _generation++;
            _lease = new CancellationTokenSource();
            _since = clock.GetUtcNow();

            // A camera that begins to watch, or to recover, looks afresh.
            if (transition.To is OperatingState.Watching or OperatingState.Recovery)
                _look++;
        }

        // The ended lease is cancelled once the gate is let go, since cancelling runs whatever was registered on it.
        ended.Cancel();
        ended.Dispose();
        return true;
    }

    /// <summary>
    /// Holds the gate until the guard is let go, so a turn checks its ticket and takes its part as one.
    /// </summary>
    public Held Hold() => new(this, _gate.EnterScope());

    /// <summary>Lets go of the lease of the state now.</summary>
    public void Dispose()
    {
        lock (_gate)
            _lease.Dispose();
    }

    /// <summary>The gate, held: while it is, a ticket can be asked whether it is still the current one.</summary>
    /// <remarks>
    /// Scoped Locking: the gate is entered when the guard is made and let go when it is disposed, and a ticket can be
    /// checked only through the guard, so no turn checks one without the gate held. As a ref struct it can't be kept
    /// across an await, so the compiler refuses holding the gate while waiting, and the gate itself never leaves
    /// this class.
    /// </remarks>
    public ref struct Held
    {
        private readonly CameraStates _states;
        private Lock.Scope _scope;

        /// <summary>The gate of these states, entered.</summary>
        internal Held(CameraStates states, Lock.Scope scope)
        {
            _states = states;
            _scope = scope;
        }

        /// <summary>Whether the ticket belongs to the state the camera is in now.</summary>
        public readonly bool IsCurrent(StateTicket ticket) => ticket.Generation == _states._generation;

        /// <summary>Lets the gate go.</summary>
        public void Dispose() => _scope.Dispose();
    }
}
