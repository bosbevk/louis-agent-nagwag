using Nagwag.Devices.Service.Camera.Pace;

namespace Nagwag.Devices.Service.Hosting.Fitting.Warmth;

/// <summary>
/// The pace of the callers' pictures on a camera that its heat has slowed, and the signs of a movement that quicken it.
/// Every device has both, and where no camera watches its heat they hold nobody back.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0137-a-host-composes-through-one-builder.md">the framework's ADR 0137: the shape of a builder</seealso>
internal static class FittedCallersPace
{
    /// <summary>Registers one pace for all callers, on the device's clock, and one reader of the signs.</summary>
    public static void Register(IServiceCollection services)
    {
        services.AddSingleton(CreatePace);
        services.AddSingleton<MovementSigns>();
    }

    /// <summary>The pace, by what the camera itself says of its heat.</summary>
    private static CallersPace CreatePace(IServiceProvider services) =>
        new(FittedCamera.WarmthIn(services), services.GetRequiredService<TimeProvider>());
}
