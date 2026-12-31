using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Guards;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.Failures;
using Nagwag.Devices.Service.Health.TimedOut;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.Messages.Camera.Holes.Notes;
using Nagwag.Devices.Service.Settings.Retries;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Camera.Trials;

/// <summary>
/// Takes the trial pictures a camera owes that failed or was stopped over its heat, so it is let in again once it
/// works, with nobody asking. It takes one only while the device is in Fault, and never while the camera does another
/// job.
/// </summary>
/// <remarks>
/// Circuit Breaker, the caller of its half-open try: the driver knows when a trial may come, and this picks the moment
/// when it disturbs nobody. It runs beside the controller, never in its queue, so a camera that hangs in a trial holds
/// back no event.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
internal sealed class CameraTrials(
    IProvesAgain? camera,
    CameraWork work,
    CameraStates states,
    PartCalls calls,
    HealthRegister register,
    TrialDeadline deadline,
    IOptions<RetriesOptions> retries,
    TimeProvider clock,
    StartupSignal signal,
    ILogger<CameraTrials> logger)
    : BackgroundService
{
    /// <summary>The part a trial asks.</summary>
    private static readonly IReadOnlyList<DevicePart> Module = [DevicePart.CameraModule];

    /// <summary>How long it gives a trial before it goes on without it.</summary>
    public TimeSpan LongestTrial => deadline.Longest;

    // Whether the last look broke, so a streak of them is told once.
    private bool _looksBreak;

    // Whether a trial has broken since one last came back, so a streak of those is told once too.
    private bool _trialsBreak;

    /// <summary>
    /// Waits for the start signal, then looks as often as its settings say until the service stops. A camera that owes
    /// no trials ends it at once.
    /// </summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await signal.WaitUntilOpenAsync(stoppingToken);
            if (camera is null)
                return;

            using var timer = new PeriodicTimer(retries.Value.CameraLookPeriod, clock);
            while (await timer.WaitForNextTickAsync(stoppingToken))
                await TryLookAsync(camera, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The service's stop ends the wait, the timer and a trial under way, and that is no failure.
        }
    }

    /// <summary>
    /// Looks once, and lets nothing but the stop end the looking: a look that breaks is told once, and again only after
    /// one has ended well.
    /// </summary>
    private async Task TryLookAsync(IProvesAgain owing, CancellationToken stoppingToken)
    {
        try
        {
            await LookAsync(owing, stoppingToken);
            _looksBreak = false;
        }
        catch (Exception failure) when (!IsTheStop(failure, stoppingToken))
        {
            if (_looksBreak)
                return;

            _looksBreak = true;
            var broke = new LookBrokeHoles(DiagnosticText.From(failure), retries.Value.CameraLookPeriod);
            logger.LogWarning("{Broke}", MessageText.Format(CameraMessage.LookBroke, broke));
        }
    }

    /// <summary>Whether this is the service's stop calling a look off, which is no failure.</summary>
    private static bool IsTheStop(Exception failure, CancellationToken stoppingToken) =>
        failure is OperationCanceledException && stoppingToken.IsCancellationRequested;

    /// <summary>
    /// Takes a trial if one is due and the device is in Fault, then checks the health if it ended well.
    /// </summary>
    private async Task LookAsync(IProvesAgain owing, CancellationToken stoppingToken)
    {
        // The driver is asked first, in any state: a program it couldn't end counts as the camera in use only when it
        // is asked, so the rest after it is measured outside Fault too.
        if (!owing.IsTrialDue)
            return;

        // The state and its ticket in one read, so the trial can never run under the state after Fault.
        if (states.Ticket is not { State: OperatingState.Fault } fault)
            return;

        // Checked at once, so callers don't wait for the next health check to be let in.
        if (await TryProveAsync(owing, fault, stoppingToken))
            await register.RefreshAsync(stoppingToken);
    }

    /// <summary>
    /// Takes one trial under Fault's ticket, once the camera is free, and says whether it ended well, a photo taken or
    /// not, since one that only found somebody in its way can change the health too.
    /// </summary>
    private async Task<bool> TryProveAsync(IProvesAgain owing, StateTicket fault, CancellationToken stoppingToken)
    {
        try
        {
            using var joined = await work.TakeWhenFreeAsync(CameraJob.Capture, fault, stoppingToken);
            try
            {
                // Held to the call's end, so the camera is never freed while the still's program may be running,
                // but for one that runs past the deadline.
                if (await calls.RunAsync(Module, owing.TakeTrialAsync, LongestTrial,
                        CallerRelease.WhenTheCallEnds, joined.Token))
                    _trialsBreak = false;
                return true;
            }
            finally
            {
                work.Free();
            }
        }
        catch (Exception failure)
        {
            Report(failure, fault, stoppingToken);
            return false;
        }
    }

    /// <summary>
    /// Writes one warning for trials that break with no part at fault, until one has come back. A module's fault or a
    /// missed deadline was marked down by its call, and one called off by the end of Fault or by the stop is no
    /// failure.
    /// </summary>
    private void Report(Exception failure, StateTicket fault, CancellationToken stoppingToken)
    {
        var calledOff = failure is OperationCanceledException &&
                        (stoppingToken.IsCancellationRequested || fault.IsEndedBy(failure));
        if (calledOff || failure is PartFailedException or DriverTimedOutException || _trialsBreak)
            return;

        _trialsBreak = true;
        var broke = new TrialBrokeHoles(DiagnosticText.From(failure));
        logger.LogWarning("{Broke}", MessageText.Format(CameraMessage.TrialBroke, broke));
    }
}
