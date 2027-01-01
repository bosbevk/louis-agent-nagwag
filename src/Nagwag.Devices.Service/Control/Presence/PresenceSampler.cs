using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Service.Camera.Pace;
using Nagwag.Devices.Service.Camera.Watching;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.Failures;
using Nagwag.Devices.Service.Health.TimedOut;
using Nagwag.Devices.Service.Messages.Control;
using Nagwag.Devices.Service.Messages.Control.Holes;
using Nagwag.Devices.Service.Messages.Control.Holes.Presence;
using Nagwag.Devices.Service.Presence;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Control.Presence;

/// <summary>
/// Reads the radar and the heat sensor every sample period, keeps only the halves trusted across the read, and queues
/// what they say changed, stamped with the state the reading was taken in, each change one line on the log. A reading
/// that fails is no evidence either way, and a run of them is reported on the register as sampling failing.
/// </summary>
/// <param name="watch">Hears every reading too, on an Eye whose camera a watch may keep open.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public sealed class PresenceSampler(
    IPresenceSensor presence,
    PresenceEvidence evidence,
    PartCalls calls,
    MovementSigns signs,
    HealthRegister register,
    CameraStates states,
    ControlQueue queue,
    IOptions<ControllerOptions> options,
    IOptions<PresenceOptions> presenceOptions,
    TimeProvider clock,
    ILogger<PresenceSampler> logger,
    WatchSenses? watch = null)
{
    /// <summary>A sample that read nothing: no half counts, so it is nothing known, never nobody there.</summary>
    private static readonly PresenceReply NothingRead = new(null, null, [], [], []);

    private int _failedInARow;

    // Whether the streak under way has its line, so it is said once and ended once. Only the sampler's loop touches it.
    private bool _isSaid;

    // The heat sensor's count as its half last counted, none before the first.
    private long? _heatMovements;

    /// <summary>Samples until it is stopped.</summary>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var edges = new PresenceEdges(options.Value);
        using var timer = new PeriodicTimer(options.Value.PresenceSamplePeriod, clock);
        while (await timer.WaitForNextTickAsync(cancellationToken))
        {
            // The ticket is read before the sensors, so what the reading says is stamped with the state it was taken
            // in.
            var ticket = states.Ticket;
            var (kept, heatMovements) = await SampleAsync(cancellationToken);

            // Before anything is queued, so the pace of the callers' pictures knows of a movement before they can.
            signs.Read(kept);

            // A reading carries no time of its own, so it is taken here, once, for the changes and for the sighting.
            var takenAt = clock.GetUtcNow();

            // The edges read it first, so the sighting carries the number of its own visit.
            var changes = edges.Observe(ticket, takenAt, kept);
            watch?.Read(kept, heatMovements, edges.Visit);
            NoteNewMovement(kept, heatMovements);
            var sighting = Sighting.SightingOf(kept, takenAt, edges.Visit);
            foreach (var change in changes)
            {
                queue.Write(new ControlInput.Sensed(change, ticket, sighting));
                NoteChange(change, ticket, kept);
            }
        }
    }

    /// <summary>
    /// Writes one line for a change the camera heard: the change, the state the reading was taken in, and what each
    /// half that counted said.
    /// </summary>
    private void NoteChange(PresenceChange change, StateTicket ticket, PresenceReply kept)
    {
        var radar = HalfEvidences.Of(kept.Radar).Wire();
        var heatSensor = HalfEvidences.Of(kept.Heat).Wire();
        var changed = new PresenceChangedHoles(change.Wire(), ticket.State, radar, heatSensor);
        logger.LogInformation("{Changed}", MessageText.Format(ControllerMessage.PresenceChanged, changed));
    }

    /// <summary>
    /// Writes one line when the heat sensor counted a new movement, on an Eye whose watch is given its time by them.
    /// </summary>
    private void NoteNewMovement(PresenceReply kept, long heatMovements)
    {
        if (watch is null || kept.Heat is null) return;

        if (heatMovements > _heatMovements)
        {
            var counted = new HeatMovementHoles(heatMovements);
            logger.LogInformation("{Counted}", MessageText.Format(ControllerMessage.HeatMovement, counted));
        }

        _heatMovements = heatMovements;
    }

    /// <summary>
    /// The halves of one reading that count, or nothing read when the reading failed, and how many new movements the
    /// heat sensor had counted, which says nothing unless its half counts.
    /// </summary>
    private async Task<(PresenceReply Kept, long HeatMovements)> SampleAsync(CancellationToken cancellationToken)
    {
        // The sensors' trust before the read, so a half whose trust changes while it is read never counts.
        var before = evidence.TrustNow();
        PresenceReading reading;
        try
        {
            var deadline = presenceOptions.Value.ReadDeadline;
            reading = await calls.RunAsync(IPresenceSensor.Parts, presence.ReadAsync, deadline,
                CallerRelease.OnCancellation, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Only the service's own stop ends the sampler.
            throw;
        }
        catch (Exception failure)
        {
            // Whatever went wrong, neither half was read: a part's own fault and a read past its deadline cost the
            // sample too.
            NoteFailure(failure);
            return (NothingRead, 0);
        }

        NoteRead();

        // A half not trusted from before the read to after it is no evidence, whatever it still says.
        return (evidence.KeepTrustedHalves(before, reading), reading.HeatMovements);
    }

    /// <summary>
    /// Counts a failed sample: reports sampling failing once a streak is long enough to be more than a stumble, and
    /// says so once for each streak.
    /// </summary>
    private void NoteFailure(Exception failure)
    {
        _failedInARow++;
        var readsToTell = options.Value.FailedReadsToTell;
        if (_failedInARow == readsToTell)
            register.MarkMonitoringFailed(MonitoringKind.PresenceSampling, IPresenceSensor.Parts);

        // A part's own fault has its line already, a read that missed its deadline always has, and a read refused while
        // an earlier call runs late goes by that call's, so here each gets one only once it makes sampling fail.
        var isToldElsewhere =
            failure is PartFailedException or DriverTimedOutException && _failedInARow < readsToTell;
        if (_isSaid || isToldElsewhere)
            return;

        _isSaid = true;
        var failing = new PresenceSamplingFailedHoles(DiagnosticText.From(failure));
        logger.LogWarning("{Failing}", MessageText.Format(ControllerMessage.PresenceSamplingFailed, failing));
    }

    /// <summary>
    /// Ends a streak of failed samples, if there was one: sampling is seen again, and says so if the streak was said.
    /// </summary>
    private void NoteRead()
    {
        if (_failedInARow == 0)
            return;

        _failedInARow = 0;
        register.ClearMonitoringFailed(MonitoringKind.PresenceSampling, IPresenceSensor.Parts);
        if (!_isSaid)
            return;

        _isSaid = false;
        logger.LogInformation("{Recovered}", MessageText.Template(ControllerMessage.PresenceSamplingRecovered));
    }
}
