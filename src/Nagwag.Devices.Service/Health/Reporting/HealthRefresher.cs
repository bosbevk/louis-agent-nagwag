using Microsoft.Extensions.Options;
using Nagwag.Devices.Service.Guards;

namespace Nagwag.Devices.Service.Health.Reporting;

/// <summary>
/// Checks every part again each refresh period, once the service has checked where it listens. Boot's check is the
/// first, so the refresher's first comes one period after the signal opens.
/// </summary>
/// <remarks>
/// An asynchronous timed background task: a hosted service awaiting a periodic timer. The timer runs on the device's
/// clock, so a test moves it without waiting, and the loop awaits each refresh before it waits for the next tick, so
/// two refreshes never overlap, as a callback timer's would.
/// </remarks>
/// <seealso href="https://learn.microsoft.com/aspnet/core/fundamentals/host/hosted-services#asynchronous-timed-background-task">Microsoft Learn: asynchronous timed background task</seealso>
internal sealed class HealthRefresher(
    StartupSignal signal,
    HealthRegister register,
    IOptions<HealthOptions> options,
    TimeProvider clock)
    : BackgroundService
{
    /// <summary>Waits for the start signal, then refreshes the register every period until the service stops.</summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // No driver is asked, and no timer made, before the service has checked where it listens.
        try
        {
            await signal.WaitUntilOpenAsync(stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        using var timer = new PeriodicTimer(options.Value.RefreshPeriod, clock);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
                await register.RefreshAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The service's stop ends the wait and the timer, and that is no failure.
        }
    }
}
