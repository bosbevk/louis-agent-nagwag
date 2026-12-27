using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Presence;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.Tests.Camera.Trials;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Testing.Clocks;

namespace Nagwag.Devices.Service.Tests.Camera.Cooling.Rigs;

/// <summary>
/// The steps in which a test lets a whole device's time pass, one sample period of its sensors each. The clock never
/// moves on while a reading of the sensors, a health check or a trial of the camera is under way.
/// </summary>
internal sealed class DeviceSteps(DeadlineClock clock, IServiceProvider services)
{
    /// <summary>How far one step moves the clock.</summary>
    public static readonly TimeSpan Length = TimeSpan.FromMilliseconds(500);

    private TimeSpan _passed;

    /// <summary>Whether the watch over the heat goes round now, counted from where these steps began.</summary>
    public bool IsARoundDue => _passed.Ticks % HeatLimits.WatchPeriod.Ticks == 0;

    /// <summary>Takes one step, and does this as the clock has moved, before it waits for the device.</summary>
    public async Task TakeAsync(Func<Task> onceMovedAsync)
    {
        var readDeadline = OptionsOf<PresenceOptions>().ReadDeadline;
        await ControllerRig.UntilTimersRanAsync(clock);
        int read = clock.CountSet(readDeadline);
        clock.Advance(Length);
        _passed += Length;
        await onceMovedAsync();

        await BecomesAsync(() => clock.CountSet(readDeadline) > read && !clock.Runs(readDeadline),
            "The sensors' next reading");
        await BecomesAsync(() => !clock.Runs(OptionsOf<HealthOptions>().CheckDeadline), "The end of the health checks");
        await BecomesAsync(() => !clock.Runs(OptionsOf<CameraOptions>().CaptureDeadline),
            "The end of the camera's trial");
    }

    /// <summary>
    /// Waits until this holds, in real time. It yields instead of sleeping, since ten minutes are hundreds of steps.
    /// </summary>
    public static async Task BecomesAsync(Func<bool> holds, string what)
    {
        var waited = Stopwatch.StartNew();
        while (!holds())
        {
            Assert.That(waited.Elapsed, Is.LessThan(TrialRig.Patience), $"{what} never came.");
            await Task.Yield();
        }
    }

    /// <summary>These settings, as the device runs with them.</summary>
    private TOptions OptionsOf<TOptions>()
        where TOptions : class => services.GetRequiredService<IOptions<TOptions>>().Value;
}
