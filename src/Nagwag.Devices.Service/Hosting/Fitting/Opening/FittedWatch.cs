using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Open;
using Nagwag.Devices.Contract.Kept.Reading;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Camera.Pace;
using Nagwag.Devices.Service.Camera.Watching;
using Nagwag.Devices.Service.FastPhotos;
using Nagwag.Devices.Service.FastPhotos.Keeping;
using Nagwag.Devices.Service.FastPhotos.Reading;
using Nagwag.Devices.Service.FastPhotos.StayingOn;
using Nagwag.Devices.Service.Frames.Keeping;
using Nagwag.Devices.Service.Frames.Strip.Drawing;
using Nagwag.Devices.Service.Frames.Strip.Warming;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.TimedOut;
using Nagwag.Devices.Service.Hosting.Fitting.Checking;
using Nagwag.Devices.Service.Kept;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.Settings.Feed;
using Nagwag.Devices.Service.Settings.Stills;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tools;

namespace Nagwag.Devices.Service.Hosting.Fitting.Opening;

/// <summary>
/// What fast photos bring to the service: the watch a program asks for, the loop that opens the camera for it, the
/// queue its photos are kept in, and the tool and the resource a program has them by.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0137-a-host-composes-through-one-builder.md">the framework's ADR 0137: the shape of a builder</seealso>
internal static class FittedWatch
{
    /// <summary>
    /// Adds all of it to a device with this type of camera when its settings turn it on, and else nothing but the
    /// check, so the device then serves and does what it would without it.
    /// </summary>
    public static void Register(IServiceCollection services, IConfiguration configuration, Type camera)
    {
        services.AddSingleton<IValidateOptions<CameraFeedOptions>>(new FastPhotosValidator(camera));

        // Read once, while the host is built. A setting that can't be read stops the start where it is bound.
        var setting = configuration[CameraFeedOptions.KeyOf(nameof(CameraFeedOptions.FastPhotos))];
        if (!bool.TryParse(setting, out var isOn) || !isOn)
            return;

        services.AddSingleton<WatchLease>();
        services.AddSingleton<WatchSenses>();
        services.AddSingleton(provider =>
            KeptLimits.CreateWithin(provider.GetRequiredService<IOptions<PhotosOptions>>().Value.MaxAge));
        services.AddSingleton<KeptPictures>();
        AddLoop(services);
        AddWhatIsServed(services);
    }

    /// <summary>
    /// Has every web call carried by the turn of a watch's answers, so one lasts until it is sent. Without fast photos
    /// there is nothing to carry.
    /// </summary>
    public static void CarryAnswers(WebApplication app)
    {
        if (app.Services.GetService<AnswerTurn>() is { } answers) app.Use(answers.CarryAsync);
    }

    /// <summary>The loop, the camera it opens, and the two ways its photos come in.</summary>
    private static void AddLoop(IServiceCollection services)
    {
        services.AddSingleton(CreateConditions);
        services.AddSingleton(CreateWarmUp);
        services.AddSingleton<StripWorker>();
        services.AddSingleton<WatchPhotos>();
        services.AddSingleton<HeldPhotos>();
        services.AddSingleton(CreateSlowedPhotos);
        services.AddSingleton(CreateWatchedCamera);
        services.AddSingleton(provider => new AlwaysOnCamera(
            provider.GetRequiredService<IOptions<CameraFeedOptions>>().Value.AlwaysOn,
            provider.GetRequiredService<TimeProvider>()));
        services.AddHostedService(provider => provider.GetRequiredService<StripWorker>());
        services.AddHostedService<WatchLoop>();
    }

    /// <summary>The tool that asks for the watch and the resource its photos are read from.</summary>
    private static void AddWhatIsServed(IServiceCollection services)
    {
        services.AddSingleton<WatchTools>();
        services.AddOptions<McpServerOptions>()
            .Configure<WatchTools>((server, watch) => FittedParts.AddTools(server, watch.ServerTools));
        services.AddSingleton(provider =>
            new KeptAddress(provider.GetRequiredService<IOptions<DeviceOptions>>().Value.Id));
        services.AddSingleton<AnswerTurn>();
        services.AddSingleton<KeptGroupResource>();
        services.AddOptions<McpServerOptions>().Configure<KeptGroupResource>(FittedParts.AddResource);
    }

    /// <summary>What comes before any watch, by the fitted camera's own word on its heat when it has one.</summary>
    private static EyeConditions CreateConditions(IServiceProvider services) =>
        new(FittedCamera.WarmthIn(services), services.GetRequiredService<HealthRegister>(),
            services.GetRequiredService<CameraStates>(), services.GetRequiredService<CallPermissions>());

    /// <summary>
    /// The strip's warm-up at the size the settings have the camera take, with a painter of its own, so it never has
    /// the turn a real photo wants.
    /// </summary>
    private static StripWarmUp CreateWarmUp(IServiceProvider services)
    {
        var still = services.GetRequiredService<IOptions<CameraStillOptions>>().Value;
        return new StripWarmUp(new JoinedStripPainter(), still.Width, still.Height,
            services.GetRequiredService<TimeProvider>(), services.GetRequiredService<ILogger<StripWarmUp>>());
    }

    /// <summary>
    /// The one owner of the open camera, within the deadline its checked settings give. A camera that can't stay open
    /// never gets this far, since those settings refuse it.
    /// </summary>
    private static WatchedCamera CreateWatchedCamera(IServiceProvider services)
    {
        var deadline = services.GetRequiredService<IOptions<CameraFeedOptions>>().Value.OpeningDeadline;
        var camera = (IStaysOpen)services.GetRequiredService<ICamera>();
        return new WatchedCamera(camera, services.GetRequiredService<PartCalls>(),
            services.GetRequiredService<HeldPhotos>(), deadline, services.GetRequiredService<TimeProvider>(),
            services.GetRequiredService<ILogger<WatchedCamera>>());
    }

    /// <summary>
    /// The single photos of a slowed watch, taken as any caller's are: with the same turn, pace and deadline.
    /// </summary>
    private static SlowedPhotos CreateSlowedPhotos(IServiceProvider services)
    {
        var usual = services.GetRequiredService<IOptions<CameraStillOptions>>().Value.ToUsualPicture();
        var pictures = new CameraPictures(services.GetRequiredService<ICamera>(),
            services.GetRequiredService<CameraWork>(), services.GetRequiredService<PartCalls>(),
            services.GetRequiredService<CallersPace>(),
            services.GetRequiredService<IOptions<CameraOptions>>().Value.CaptureDeadline, usual);
        return new SlowedPhotos(pictures, services.GetRequiredService<WatchPhotos>(),
            services.GetRequiredService<TimeProvider>());
    }
}
