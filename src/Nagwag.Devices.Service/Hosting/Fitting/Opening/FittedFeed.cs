using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Drivers.Camera.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Feed;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Service.Camera.Trials;
using Nagwag.Devices.Service.Hosting.Fitting.Checking;
using Nagwag.Devices.Service.Hosting.Stopping;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.Settings.Feed;
using Nagwag.Devices.Service.Settings.Stills;

namespace Nagwag.Devices.Service.Hosting.Fitting.Opening;

/// <summary>
/// The board's own camera as its settings want it: taking single photos alone, or able to be kept open between them,
/// and how long it may take to prove itself.
/// </summary>
internal static class FittedFeed
{
    /// <summary>Adds the open camera's settings, checked as the service starts whatever camera is fitted.</summary>
    public static void AddSettings(IServiceCollection services)
    {
        services.AddSingleton(FeedLimits.Provisional);
        services.AddSingleton<IValidateOptions<CameraFeedOptions>, CameraFeedOptionsValidator>();
        CameraFeedOptions.AddTo(services).ValidateOnStart();
    }

    /// <summary>
    /// Adds the board's camera, unless a test gave its own first, and the deadlines a real one that is kept open holds.
    /// It starts no program until a photo or an opening is asked for.
    /// </summary>
    public static void AddHardware(IServiceCollection services)
    {
        // The container makes the single photos' camera and the open one's program port once, only for a camera that is
        // kept open, and lets both go, the port first since it was made last.
        services.AddSingleton(CreateStills);
        services.AddSingleton(CreatePort);
        services.TryAddSingleton<ICameraHardware>(CreateHardware);
        services.AddSingleton<IValidateOptions<CameraFeedOptions>, OpenCameraProofValidator>();
        services.AddSingleton<IValidateOptions<OrderlyStopOptions>, OpenCameraStopValidator>();
    }

    /// <summary>
    /// The camera's own deadline to prove itself in at the start, when the camera fitted can be kept open, or none, and
    /// then it has every other driver's.
    /// </summary>
    public static TimeSpan? ProofDeadlineIn(IServiceProvider services) =>
        CanStayOpen(services) ? services.GetRequiredService<IOptions<CameraFeedOptions>>().Value.OpeningDeadline : null;

    /// <summary>
    /// How long a trial of the camera fitted may take: a whole proof for one that can be kept open, and a photo's time
    /// for any other.
    /// </summary>
    public static TrialDeadline TrialDeadlineIn(IServiceProvider services) =>
        new(CanStayOpen(services), services.GetRequiredService<IOptions<CameraOptions>>(),
            services.GetRequiredService<IOptions<CameraFeedOptions>>());

    /// <summary>
    /// Whether the board's camera, or a test's in its place, can be kept open. A camera handed in whole has none here.
    /// </summary>
    private static bool CanStayOpen(IServiceProvider services) =>
        services.GetService<ICameraHardware>() is { CanStayOpen: true };

    /// <summary>The board's camera: single photos alone, unless the settings let it be kept open.</summary>
    private static ICameraHardware CreateHardware(IServiceProvider services)
    {
        if (!services.GetRequiredService<IOptions<CameraFeedOptions>>().Value.KeepOpen)
            return CreateStills(services);

        // The one record of this camera's heat: the driver's watch is given this very one.
        var clock = services.GetRequiredService<TimeProvider>();
        var heat = new CameraHeat(HeatLimits.Highest, clock);
        return new FedCameraHardware(services.GetRequiredService<RpicamFeedPort>(),
            services.GetRequiredService<RpicamCameraHardware>(), heat, services.GetRequiredService<FeedLimits>(),
            clock);
    }

    /// <summary>The still utility on the board, on the still's checked numbers.</summary>
    // It reads the still's settings alone, never the camera's ranges, whose check needs the very camera made here.
    private static RpicamCameraHardware CreateStills(IServiceProvider services) =>
        new(services.GetRequiredService<IOptions<CameraStillOptions>>().Value.ToSettings(),
            services.GetRequiredService<RpicamLimits>(), services.GetRequiredService<TimeProvider>());

    /// <summary>The camera's video program on the board, beside the camera that takes its single photos.</summary>
    private static RpicamFeedPort CreatePort(IServiceProvider services)
    {
        var stills = services.GetRequiredService<RpicamCameraHardware>();
        var settings = services.GetRequiredService<IOptions<CameraFeedOptions>>().Value.ToSettings(stills.Settings);
        return new RpicamFeedPort(stills, settings, services.GetRequiredService<RpicamLimits>(),
            services.GetRequiredService<FeedLimits>(), services.GetRequiredService<TimeProvider>());
    }
}
