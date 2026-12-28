using Microsoft.Extensions.DependencyInjection.Extensions;
using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Board.Heat.Hardware;
using Nagwag.Devices.Drivers.Board.Heat.Hardware.Sysfs;
using Nagwag.Devices.Service.Health.Reporting;

namespace Nagwag.Devices.Service.Hosting.Fitting.Warmth;

/// <summary>
/// The thermometer in the Pi's own chip, which every device has, and what the health says by it. It is no part of the
/// device's profile, so its health never counts it among the parts and a stop never waits for it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0137-a-host-composes-through-one-builder.md">the framework's ADR 0137: the shape of a builder</seealso>
internal static class FittedThermometer
{
    /// <summary>
    /// Registers the thermometer, unless a test gave its own first, and the one reader over it, on the device's clock.
    /// </summary>
    public static void Register(IServiceCollection services)
    {
        // A computer with no such chip has the real one too, and its health then says it can't be read.
        services.TryAddSingleton<IPiThermometer>(_ => new SysfsPiThermometer());
        services.AddSingleton<PiTemperatureReader>();
        services.AddSingleton(CreateEyeWarmth);
    }

    /// <summary>
    /// What the health says of the device's warmth: by the camera's own watch where it has one, else by the reader.
    /// </summary>
    private static EyeWarmth CreateEyeWarmth(IServiceProvider services) =>
        new(FittedCamera.WarmthIn(services), services.GetRequiredService<PiTemperatureReader>(),
            services.GetRequiredService<TimeProvider>());
}
