using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Camera.Open;
using Nagwag.Devices.Contract.Camera.Watching;
using Nagwag.Devices.Contract.Kept;
using Nagwag.Devices.Contract.Time;
using Nagwag.Devices.Service.Camera.Watching;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.FastPhotos.Keeping;
using Nagwag.Devices.Service.FastPhotos.StayingOn;
using Nagwag.Devices.Service.Guards;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.Messages.Camera.Holes.Watching;
using Nagwag.Devices.Service.Messages.Start;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.FastPhotos;

/// <summary>
/// Looks twice a second, and at once when the Eye's state changes, at what a watch may have of the camera, and has the
/// camera opened, held, let go or asked for single photos by that.
/// </summary>
/// <remarks>
/// A control loop: each look compares what may be with what is and closes the gap, so a look that was missed or broke
/// is made good by the next. Should the looks stop, the camera closes by itself, since each only holds it until a
/// moment it was told.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class WatchLoop(
    WatchLease lease,
    EyeConditions conditions,
    CameraStates states,
    WatchedCamera camera,
    AlwaysOnCamera alwaysOn,
    HeldPhotos held,
    SlowedPhotos slowed,
    StartupSignal signal,
    TimeProvider clock,
    ILogger<WatchLoop> logger) : BackgroundService
{
    /// <summary>How often it looks.</summary>
    public static TimeSpan Period { get; } = TimeSpan.FromSeconds(0.5);

    // Whether the last look broke, so a streak of them is told once.
    private bool _looksBreak;

    /// <summary>Waits for the start's signal, then looks until the service stops, and lets the camera go.</summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await signal.WaitUntilOpenAsync(stoppingToken);
            logger.LogInformation("{Started}", MessageText.Template(DeviceServiceStartMessage.FastPhotosOn));
            if (alwaysOn.IsOn)
                logger.LogInformation("{Started}", MessageText.Template(DeviceServiceStartMessage.AlwaysOn));
            await LookUntilStoppedAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The service's stop, which is no failure.
        }
        finally
        {
            // Its program is waited for by the camera's own stop, which has a deadline for it.
            LetGoOfAll();
        }
    }

    /// <summary>One look after another, each at its time or as soon as the state before it has ended.</summary>
    private async Task LookUntilStoppedAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Period, clock);
        var tick = timer.WaitForNextTickAsync(stoppingToken).AsTask();
        while (true)
        {
            var ticket = states.Ticket;
            TryLook(ticket);

            var stateEnded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            await using (ticket.Lease.Register(() => stateEnded.TrySetResult()))
                await Task.WhenAny(tick, stateEnded.Task);

            // A timer may be waited for once at a time, so the wait goes on over a look the state caused.
            if (!tick.IsCompleted) continue;

            await tick;
            tick = timer.WaitForNextTickAsync(stoppingToken).AsTask();
        }
    }

    /// <summary>
    /// Looks once. A look that breaks lets the camera go, is told once until one has ended well, and stops nothing.
    /// </summary>
    private void TryLook(StateTicket ticket)
    {
        try
        {
            Look(ticket);
            _looksBreak = false;
        }
        catch (Exception failure)
        {
            LetGoOfAll();
            if (_looksBreak) return;

            _looksBreak = true;
            TryStep(() => TellBroken(failure));
        }
    }

    /// <summary>Writes the one warning of a streak of looks that broke.</summary>
    private void TellBroken(Exception failure)
    {
        var broke = new WatchLookBrokeHoles(DiagnosticText.From(failure));
        logger.LogWarning("{Broke}", MessageText.Format(CameraMessage.WatchLookBroke, broke));
    }

    /// <summary>
    /// Gives the watch what it may have now, and takes back the rest. A camera that stays on is held either way, and
    /// the watch decides only about its photos.
    /// </summary>
    private void Look(StateTicket ticket)
    {
        var before = conditions.ReadIn(ticket.State);
        var now = lease.Look(before);
        var staysUntil = alwaysOn.FindHold(before.Heat);
        if (now.State is WatchState.Open && lease.HeldUntil is { } until)
        {
            slowed.Stop();
            held.Begin(until);
            camera.Keep(staysUntil is { } longer ? SteadyMoment.FindLater(until, longer) : until);
            if (camera.WhyNone is { } why) held.NoteNone(why);
            return;
        }

        var isByHeat = now.Reason is WatchReason.Heat or WatchReason.HeatUnread;
        // Before it is let go, or nobody would hear of an opening that had just failed. One that is closed by now did
        // only what it should, since it closes by itself as the watch ends.
        if (!isByHeat && camera.WhyNone is { } whyNone and not GapReason.CameraClosed) held.NoteNone(whyNone);
        if (staysUntil is { } stays) camera.Keep(stays);
        else camera.LetGo(now.Reason is WatchReason.DeviceState ? LetGoWhy.State : LetGoWhy.Asked);
        held.End(isByHeat);
        if (now.State is WatchState.Slowed) slowed.TakeWhenDue(ticket);
        else slowed.Stop();
    }

    /// <summary>
    /// Lets the camera go and calls every photo off, each whatever becomes of the others. It never throws.
    /// </summary>
    private void LetGoOfAll()
    {
        TryStep(() => camera.LetGo(LetGoWhy.Asked));
        TryStep(slowed.Stop);
        TryStep(() => held.End(isByHeat: false));
    }

    /// <summary>Does this, and goes on when it breaks.</summary>
    private static void TryStep(Action step)
    {
        try
        {
            step();
        }
        catch (Exception)
        {
            // The look that broke first is the one that is told. A camera that missed this closes by itself.
        }
    }
}
