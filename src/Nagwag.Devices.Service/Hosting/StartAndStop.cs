using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Hosting.Qualification;
using Nagwag.Devices.Service.Hosting.Stopping;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.Settings.Retries;

namespace Nagwag.Devices.Service.Hosting;

/// <summary>
/// What the device does of its own around the host's start and stop: the start's qualification of its drivers, the
/// lights' inhibit, which both ends share, and the orderly stop, each bound by a deadline the device's clock can make;
/// and the settings of its waits and tries, checked whatever parts it has.
/// </summary>
internal static class StartAndStop
{
    /// <summary>
    /// Registers them, the drivers to qualify and the drivers to stop read from the container once it is built.
    /// </summary>
    public static void Register(
        IServiceCollection services, Func<IServiceProvider, IReadOnlyList<QualifyingDriver>> qualifying,
        Func<IServiceProvider, IReadOnlyList<StoppingDriver>> stopping)
    {
        services.AddSingleton<IValidateOptions<RetriesOptions>, RetriesOptionsValidator>();
        RetriesOptions.AddTo(services).ValidateOnStart();
        services.AddSingleton<IValidateOptions<QualificationOptions>, QualificationOptionsValidator>();
        services.AddOptions<QualificationOptions>().BindConfiguration(QualificationOptions.Section).ValidateOnStart();
        services.AddSingleton(provider => new StartupQualification(
            qualifying(provider), provider.GetRequiredService<PartCalls>(),
            provider.GetRequiredService<HealthRegister>(), provider.GetRequiredService<LightsInhibit>(),
            provider.GetRequiredService<IOptions<QualificationOptions>>(), provider.GetRequiredService<TimeProvider>(),
            provider.GetRequiredService<ILogger<StartupQualification>>()));

        // A device with no lights has an inhibit and a stop that hold nothing.
        services.AddSingleton(provider => new LightsInhibit(
            provider.GetService<IInfraredLights>(), provider.GetRequiredService<PartCalls>(),
            provider.GetRequiredService<TimeProvider>()));
        services.AddSingleton<IValidateOptions<OrderlyStopOptions>, OrderlyStopOptionsValidator>();
        services.AddOptions<OrderlyStopOptions>().BindConfiguration(OrderlyStopOptions.Section).ValidateOnStart();
        services.AddSingleton(provider => new OrderlyStop(
            provider.GetRequiredService<LightsInhibit>(), provider.GetService<IInfraredLights>(), stopping(provider),
            provider.GetRequiredService<StartupQualification>(), provider.GetRequiredService<PartCalls>(),
            provider.GetRequiredService<HealthRegister>(), provider.GetRequiredService<IOptions<OrderlyStopOptions>>(),
            provider.GetRequiredService<TimeProvider>(), provider.GetRequiredService<ILogger<OrderlyStop>>()));
    }

    /// <summary>How long the letting go of the board's pins is waited for, from the checked settings.</summary>
    public static TimeSpan PinReleaseIn(IServiceProvider services) =>
        services.GetRequiredService<IOptions<RetriesOptions>>().Value.LongestPinRelease;
}
