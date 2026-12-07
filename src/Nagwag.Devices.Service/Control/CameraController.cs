using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Control.Events;
using Nagwag.Devices.Service.Control.Presence;
using Nagwag.Devices.Service.Control.Work;
using Nagwag.Devices.Service.Guards;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Messages.Control;
using Nagwag.Devices.Service.Messages.Control.Holes;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Control;

/// <summary>
/// Runs the camera's states. Once the service has checked where it listens, it runs Boot's check, then reads every
/// input from its one queue and takes each change to its end, the ledger's follow-ups and the new state's entry
/// included, before it reads the next.
/// </summary>
/// <remarks>
/// Event-Driven Consumer with a single reader: the event flow, the sensors, the health register and the clock only
/// write into the queue, and this alone changes the state, so two changes can never interleave. An input the
/// controller's own work made is a fencing token: it counts only in the state that made it.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
/// <seealso href="https://www.enterpriseintegrationpatterns.com/patterns/messaging/EventDrivenConsumer.html">Enterprise Integration Patterns: Event-Driven Consumer</seealso>
internal sealed class CameraController(
    StartupSignal signal,
    CameraStates states,
    EventLedger ledger,
    HealthRegister register,
    ControlQueue queue,
    ControllerActions actions,
    OngoingWork ongoing,
    PresenceSampler sampler,
    IEventFlow flow,
    ILogger<CameraController> logger)
    : BackgroundService
{
    private readonly Lock _gate = new();

    /// <summary>The timers its states started that haven't been seen to end well, watched beside its parts.</summary>
    private readonly List<Task> _timers = [];

    /// <summary>Says a timer was added since the watched ones were last taken.</summary>
    private TaskCompletionSource _timerAdded = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>The newest health revision the controller has read, so an older one heard later is old news.</summary>
    private long _newestRevision;

    /// <summary>Waits for the start signal, checks the parts, then runs until the service stops.</summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Nothing is checked, read or moved before the service has checked where it listens.
        try
        {
            await signal.WaitUntilOpenAsync(stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        register.ReadinessChanged += OnReadinessChanged;
        try
        {
            await actions.EnterAsync(states.Current, states.Ticket, stoppingToken);
            await RunAsync(stoppingToken);
        }
        finally
        {
            // The service's stop has stopped the work too, and the controller ends only once it has.
            register.ReadinessChanged -= OnReadinessChanged;
            await ongoing.WaitUntilEndedAsync();
        }
    }

    /// <summary>
    /// Samples the sensors, reads the event flow and reads the queue, side by side, until the service stops, and
    /// watches every timer a state starts beside them. One that fails stops the others, and its failure ends the
    /// controller.
    /// </summary>
    private async Task RunAsync(CancellationToken stoppingToken)
    {
        using var running = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);

        // The sampler's clock is set before the queue is read, so a reading after the first change is never missed.
        List<Task> parts =
            [sampler.RunAsync(running.Token), ReadFlowAsync(running.Token), ReadQueueAsync(running.Token)];
        while (parts.Count > 0)
        {
            // A timer added while this waits wakes it, so its failure is seen even while the queue waits for input.
            var (timers, added) = WatchedTimers();
            var ended = await Task.WhenAny([.. parts, .. timers, added]);
            parts.Remove(ended);
            if (!ended.IsFaulted)
                continue;

            await running.CancelAsync();
            await Task.WhenAll([.. parts, .. WatchedTimers().Timers])
                .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            await ended;
        }

        await Task.WhenAll(WatchedTimers().Timers);
    }

    /// <summary>Hands a timer a state started to the controller to watch.</summary>
    private void Watch(Task timer)
    {
        lock (_gate)
        {
            _timers.Add(timer);
            _timerAdded.TrySetResult();
        }
    }

    /// <summary>
    /// The timers still to watch, those that ended well let go, and the signal of the next one added.
    /// </summary>
    private (Task[] Timers, Task Added) WatchedTimers()
    {
        lock (_gate)
        {
            _timers.RemoveAll(timer => timer.IsCompletedSuccessfully);
            if (_timerAdded.Task.IsCompleted)
                _timerAdded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            return ([.. _timers], _timerAdded.Task);
        }
    }

    /// <summary>Puts each input of the event flow on the queue, as it comes.</summary>
    private async Task ReadFlowAsync(CancellationToken cancellationToken)
    {
        await foreach (var input in flow.ReadAllAsync(cancellationToken))
            queue.Write(new ControlInput.FromFlow(input));
    }

    /// <summary>Takes each input in turn, and runs what it does to its end before the next.</summary>
    private async Task ReadQueueAsync(CancellationToken cancellationToken)
    {
        await foreach (var input in queue.ReadAllAsync(cancellationToken))
            await ReadAsync(input, cancellationToken);
    }

    /// <summary>What one input does, by where it came from.</summary>
    private Task ReadAsync(ControlInput input, CancellationToken cancellationToken) => input switch
    {
        ControlInput.Made made => ReadStampedAsync(made.Input, made.Ticket, cancellationToken),
        ControlInput.Sensed sensed => ReadStampedAsync(InputOf(sensed.Change), sensed.Ticket, cancellationToken),
        ControlInput.FromFlow fromFlow =>
            ChangeAllAsync(ledger.Read(fromFlow.Input, states.Current), cancellationToken),
        ControlInput.HealthChanged changed => ReadHealthAsync(changed.Report, cancellationToken),
        _ => Task.CompletedTask
    };

    /// <summary>An input the controller's own work made counts only in the state it was made in.</summary>
    private Task ReadStampedAsync(StateInput input, StateTicket ticket, CancellationToken cancellationToken)
    {
        var current = states.Ticket.Generation;
        if (ticket.Generation == current)
            return ChangeAsync(input, cancellationToken);

        var dropped = new StaleInputDroppedHoles(input.Kind, ticket.Generation, current);
        logger.LogDebug("{Dropped}", MessageText.Format(ControllerMessage.StaleInputDropped, dropped));
        return Task.CompletedTask;
    }

    /// <summary>
    /// A change of the device's readiness, unless a newer one, or Boot's last check, was read already: a lost part
    /// brings Fault, and every part back ends it.
    /// </summary>
    private Task ReadHealthAsync(HealthRegister.ReadinessReport report, CancellationToken cancellationToken)
    {
        // The register announces outside its lock, so changes can arrive out of order; one no newer than what was read
        // already is dropped, whichever order it came in.
        if (report.Revision <= Math.Max(_newestRevision, actions.CheckedRevision))
            return Task.CompletedTask;

        _newestRevision = report.Revision;

        return report.Readiness switch
        {
            Readiness.Lost => ChangeAsync(StateInput.RequiredLost(afterFirstCheck: true), cancellationToken),
            Readiness.Ready => ChangeAsync(StateInput.FaultCleared(), cancellationToken),
            _ => Task.CompletedTask
        };
    }

    /// <summary>Feeds each input in turn.</summary>
    private async Task ChangeAllAsync(IReadOnlyList<StateInput> inputs, CancellationToken cancellationToken)
    {
        foreach (var input in inputs)
            await ChangeAsync(input, cancellationToken);
    }

    /// <summary>
    /// Feeds one input to the table. A change is followed by the ledger, whose answers are fed first, and then the
    /// new state's entry, unless a follow-up already moved the camera on.
    /// </summary>
    private async Task ChangeAsync(StateInput input, CancellationToken cancellationToken)
    {
        var from = states.Current;
        if (!states.TryChange(input, out var transition))
        {
            var refused = new InputRefusedHoles(from, input.Kind);
            logger.LogInformation("{Refused}", MessageText.Format(ControllerMessage.InputRefused, refused));
            return;
        }

        if (transition.From == transition.To)
        {
            KeepWorking(input, transition.To, cancellationToken);
            return;
        }

        // The old state's work was stopped by the change, and ends before anything of the new state begins.
        var ticket = states.Ticket;
        register.ClearHeldWork();
        await ongoing.WaitUntilEndedAsync();
        await ChangeAllAsync(ledger.Follow(input, transition), cancellationToken);

        // A state a follow-up already left never runs its entry or its work, so it never acts for a moment it wasn't
        // in.
        if (states.Ticket.Generation != ticket.Generation)
            return;

        await actions.EnterAsync(transition.To, ticket, cancellationToken);
        Watch(actions.StartTimer(transition.To, ticket, cancellationToken));
        if (states.Ticket.Generation == ticket.Generation)
            ongoing.Start(transition.To, ticket, cancellationToken);
    }

    /// <summary>
    /// An input that keeps the state answers its work: a failure rests it, or past its last retry holds it, and the
    /// end of a rest runs it again.
    /// </summary>
    private void KeepWorking(StateInput input, OperatingState state, CancellationToken cancellationToken)
    {
        var ticket = states.Ticket;
        if (input.Kind == InputKind.RetryWork)
        {
            ongoing.RunAgain(state, ticket, cancellationToken);
            return;
        }

        if (input.Kind != InputKind.WorkFailed || ongoing.TryRetry(ticket, cancellationToken, out var failure))
            return;

        register.MarkWorkHeld(state, failure);
        var held = new WorkHeldHoles(state, failure.Wire());
        logger.LogError("{Held}", MessageText.Format(ControllerMessage.WorkHeld, held));
    }

    /// <summary>What the table hears of a change the sensors' readings made.</summary>
    private StateInput InputOf(PresenceChange change) => change switch
    {
        PresenceChange.Sensed => StateInput.PresenceSensed(),
        PresenceChange.Gone => StateInput.PresenceGone(drivingEventAccepted: ledger.DrivingAccepted),
        PresenceChange.InZone => StateInput.TargetInZone(),
        _ => StateInput.TargetLeft()
    };

    /// <summary>Hands a change of readiness to the queue, and never changes the state itself.</summary>
    private void OnReadinessChanged(HealthRegister.ReadinessReport report) =>
        queue.Write(new ControlInput.HealthChanged(report));
}
