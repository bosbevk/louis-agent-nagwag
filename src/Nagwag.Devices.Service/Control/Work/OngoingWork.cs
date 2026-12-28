using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Control.Work.Failures;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Health.Failures;
using Nagwag.Devices.Service.Messages.Control;
using Nagwag.Devices.Service.Messages.Control.Holes;
using Nagwag.Devices.Service.Settings.Retries;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Control.Work;

/// <summary>
/// Runs the work of the state the camera is in, under that state's lease, and tells the controller when it fails with
/// no part at fault. A failed work rests, then runs again, until the retries say it is held. A device without motors
/// has neither a sweep nor a way home, and then no state has any work.
/// </summary>
/// <remarks>
/// Supervisor, as Erlang's: the work never decides what its failure means. It reports a failure as an input stamped
/// with its state's ticket, and the controller, the one reader, answers it, so a failure from a state already left
/// is dropped like any stale input and the retries never race a change of state.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
/// <seealso href="https://www.erlang.org/doc/system/sup_princ.html">Erlang/OTP: supervisor behaviour</seealso>
public sealed class OngoingWork(
    Sweep? sweep,
    RecoveryReturn? recoveryReturn,
    ControlQueue queue,
    TimeProvider clock,
    IOptions<RetriesOptions> retries,
    ILogger<OngoingWork> logger)
{
    private Task _running = Task.CompletedTask;
    private int _failures;
    private int _lastFailure;

    /// <summary>How often the work of this state has failed since it was entered.</summary>
    public int FailureCount => _failures;

    /// <summary>Starts the work of a state just entered, its earlier failures forgotten.</summary>
    public void Start(OperatingState state, StateTicket ticket, CancellationToken stoppingToken)
    {
        _failures = 0;
        RunAgain(state, ticket, stoppingToken);
    }

    /// <summary>Runs the state's work again, after its rest.</summary>
    public void RunAgain(OperatingState state, StateTicket ticket, CancellationToken stoppingToken) =>
        _running = (state, sweep, recoveryReturn) switch
        {
            (OperatingState.Watching, { } watch, _) =>
                SuperviseAsync(state, ticket, token => watch.RunAsync(ticket, token), stoppingToken),
            (OperatingState.Recovery, _, { } wayHome) =>
                SuperviseAsync(state, ticket, token => wayHome.RunAsync(ticket, token), stoppingToken),
            _ => Task.CompletedTask
        };

    /// <summary>
    /// Counts a failure of the state's work and rests it before it runs again; past the last retry it isn't, and the
    /// code of where it failed is handed back.
    /// </summary>
    public bool TryRetry(StateTicket ticket, CancellationToken stoppingToken, out WorkFailure failure)
    {
        _failures++;
        failure = (WorkFailure)Volatile.Read(ref _lastFailure);
        if (!WorkRetries.TryFindPause(_failures, retries.Value.WorkTriesAgain, out var pause))
            return false;

        _running = RestAsync(pause, ticket, stoppingToken);
        return true;
    }

    /// <summary>Waits until the work, or its rest, has ended; a state's change has already ended it.</summary>
    public Task WaitUntilEndedAsync() => _running;

    /// <summary>Runs the work under its state's lease, and reports a failure with no part at fault.</summary>
    private async Task SuperviseAsync(
        OperatingState state, StateTicket ticket, Func<CancellationToken, Task> work, CancellationToken stoppingToken)
    {
        using var joined = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken, ticket.Lease);
        try
        {
            await work(joined.Token);
        }
        // The state's end, a turn's refusal for a state already changed too, or the service's stop: no failure.
        catch (OperationCanceledException ended) when (joined.IsCancellationRequested || ticket.IsEndedBy(ended))
        {
        }
        // The part's own call has marked it down, a turn past its deadline too, and the lost readiness moves the state;
        // the work only stops.
        catch (Exception marked) when (marked is PartFailedException or DriverTimedOutException)
        {
        }
        catch (Exception failure)
        {
            Report(state, ticket, failure);
        }
    }

    /// <summary>
    /// Keeps the code of where the work failed, logs it with a clean word of why, and hands the controller a failure
    /// stamped with its state's ticket.
    /// </summary>
    private void Report(OperatingState state, StateTicket ticket, Exception failure)
    {
        var code = WorkFailures.Of(failure);
        Volatile.Write(ref _lastFailure, (int)code);

        var failed = new WorkFailedHoles(state, code.Wire(), DiagnosticText.From(WorkFailures.Cause(failure)));
        logger.LogWarning("{Failed}", MessageText.Format(ControllerMessage.WorkFailed, failed));
        queue.Write(new ControlInput.Made(StateInput.WorkFailed(isCurrentGeneration: true), ticket));
    }

    /// <summary>Rests the work, then asks the controller to run it again, unless its state ends first.</summary>
    private async Task RestAsync(TimeSpan pause, StateTicket ticket, CancellationToken stoppingToken)
    {
        using var joined = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken, ticket.Lease);
        await Task.Delay(pause, clock, joined.Token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (joined.IsCancellationRequested)
            return;

        queue.Write(new ControlInput.Made(StateInput.RetryWork(isCurrentGeneration: true), ticket));
    }
}
