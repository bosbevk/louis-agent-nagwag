using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware.Power;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Camera.Pace;
using Nagwag.Devices.Service.Camera.Trials;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Control.Events;
using Nagwag.Devices.Service.Control.Lights;
using Nagwag.Devices.Service.Control.Presence;
using Nagwag.Devices.Service.Control.Work;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Frames.Keeping;
using Nagwag.Devices.Service.Guards;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.Noticed;
using Nagwag.Devices.Service.Hosting.Fitting.Checking;
using Nagwag.Devices.Service.Hosting.Qualification;
using Nagwag.Devices.Service.Hosting.Stopping;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.Settings.Retries;
using Nagwag.Devices.Service.Settings.Stills;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tools;

namespace Nagwag.Devices.Service.Hosting.Fitting;

/// <summary>
/// What the camera brings to the service once it is fitted: its settings, its pictures' store, its tools, and the
/// controller that runs its states.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0137-a-host-composes-through-one-builder.md">the framework's ADR 0137: the shape of a builder</seealso>
internal static class FittedCamera
{
    /// <summary>
    /// Serves the camera, given as it is or made by the container: its reach checked against the kind of device it is
    /// on, its range against its reach, its pictures' store, address and resource, and its tools once the range is
    /// known. Whether it is a pretend one decides on the strip under its photos, and stands there.
    /// </summary>
    public static void AddCamera(
        IServiceCollection services, ServiceDescriptor camera, DeviceProfile profile, bool isPretend)
    {
        // The camera's ranges are an option from its settings, checked against the camera's reach as the service
        // starts, so a range the camera can't keep stops it before it serves a call; the settings bind themselves,
        // strictly. The camera is held as a camera, never as a bare aim mount, so another part that turns can't
        // stand in for it.
        services.Add(camera);
        services.AddSingleton<IValidateOptions<CameraOptions>, CameraOptionsValidator>();
        services.AddSingleton<IValidateOptions<CameraOptions>>(provider =>
            new CameraKindValidator(profile, provider.GetRequiredService<ICamera>()));
        CameraOptions.AddTo(services).ValidateOnStart();

        // The numbers a real camera's stills are taken with are checked as the service starts, under a pretend camera
        // too, by the limits its driver holds, so a misspelt or impossible one is found long before the bench.
        services.AddSingleton(RpicamLimits.Provisional);
        services.AddSingleton<IValidateOptions<CameraStillOptions>, CameraStillOptionsValidator>();
        CameraStillOptions.AddTo(services).ValidateOnStart();
        if (camera.ImplementationFactory is not null)
            AddDriversInputs(services);

        // The numbers the camera's controller runs by are checked as the service starts too, against the camera's
        // range, the motion sensor's hold and the radar's own reach. A camera's profile always brings the presence
        // sensor, and with it the limits its driver holds.
        services.AddSingleton<IValidateOptions<ControllerOptions>, ControllerOptionsValidator>();

        // Every camera is asked with them whether it can stay open, one handed in too, since it may not beside the real
        // sensors.
        services.AddSingleton<IValidateOptions<ControllerOptions>, MovementPhotoValidator>();
        services.AddOptions<ControllerOptions>().BindConfiguration(ControllerOptions.Section).ValidateOnStart();

        // How long, how many and how much is kept is checked as the service starts, and made into the store's limits
        // once.
        services.AddSingleton<IValidateOptions<PhotosOptions>, PhotosOptionsValidator>();
        PhotosOptions.AddTo(services).ValidateOnStart();
        services.AddSingleton(CreateFrameLimits);

        // The pictures are kept in one store on the device's clock, and each is read back at an address that carries
        // the device's id.
        services.AddSingleton(CreateFrameStore);
        services.AddSingleton(CreateFrameAddress);
        services.AddSingleton<FrameResource>();
        services.AddSingleton<CameraWork>();

        // Ahead of the picture's tool, so a camera that turns lists its turns first.
        if (profile.Turns)
            AddHeadTools(services);
        services.AddSingleton(provider => CreateCameraTools(provider, profile, isPretend));
        services.AddOptions<McpServerOptions>()
            .Configure<CameraTools>((server, cameraTools) => FittedParts.AddTools(server, cameraTools.ServerTools));
        services.AddOptions<McpServerOptions>().Configure<FrameResource>(FittedParts.AddResource);

        // The camera itself is asked for its trials, so only the driver whose still failed is ever tried again.
        services.AddHostedService(CreateCameraTrials);
    }

    /// <summary>
    /// Runs the camera's states: the flow it reads, and opens again when it's lost, what it knows of its events, its
    /// one queue of inputs, the actions each state takes, the work each state does with the head on a device that
    /// turns, the presence it samples, and the controller that reads them all once the service has started.
    /// </summary>
    public static void AddController(IServiceCollection services, IEventFlow flow, DeviceProfile profile)
    {
        services.AddSingleton(flow);
        services.AddSingleton<FlowReader>();
        services.AddSingleton<ClosedRequests>();
        services.AddSingleton(CreateEventLedger);
        services.AddSingleton<ControlQueue>();
        services.AddSingleton(CreateControllerActions);
        if (profile.Turns)
            AddHeadsWork(services);
        services.AddSingleton(CreateOngoingWork);
        services.AddSingleton<PresenceSampler>();
        services.AddHostedService<CameraController>();
    }

    /// <summary>
    /// What a real camera's driver is made with: the board's camera and the switch of its power, the device's one
    /// reader of the Pi's chip, the service's log for its notes, and the device's clock.
    /// </summary>
    public static CameraInputs InputsIn(IServiceProvider services) =>
        new(services.GetRequiredService<ICameraHardware>(), services.GetRequiredService<PiTemperatureReader>(),
            services.GetRequiredService<ICameraPower>(), services.GetRequiredService<CameraLog>(),
            services.GetRequiredService<TimeProvider>());

    /// <summary>
    /// The camera when a failed still of its own holds it down until a trial, and nothing when it owes none, as the
    /// pretend one, or when the device has no camera.
    /// </summary>
    internal static IProvesAgain? ProvingIn(IServiceProvider services) =>
        services.GetService<ICamera>() as IProvesAgain;

    /// <summary>
    /// The camera when its driver watches the heat and can tell of it, and nothing when it watches none, as the pretend
    /// one, or when the device has no camera.
    /// </summary>
    internal static IReportsWarmth? WarmthIn(IServiceProvider services) =>
        services.GetService<ICamera>() as IReportsWarmth;

    /// <summary>What the controller does with the head by itself: Watching's sweep and Recovery's return.</summary>
    private static void AddHeadsWork(IServiceCollection services)
    {
        services.AddSingleton<HeadTurns>();
        services.AddSingleton<Sweep>();
        services.AddSingleton<RecoveryReturn>();
    }

    /// <summary>
    /// Holds what a driver the container makes is made with, so a device given a camera as it is never has the board's.
    /// </summary>
    private static void AddDriversInputs(IServiceCollection services)
    {
        // The hardware is the container's, which lets it go, unless a test gave its own first.
        services.TryAddSingleton<ICameraHardware>(CreateCameraHardware);

        // Its power is read from the kernel's file, unless a test gave a switch of its own. On a computer with no such
        // file it can't be read, which is an answer too, and the camera is watched all the same.
        services.TryAddSingleton<ICameraPower>(_ => new SysfsCameraPower());
        services.AddSingleton<CameraLog>();

        // Only a real camera's stills take the time their settings allow, so only it holds the deadlines above them;
        // each check runs beside the setting's own.
        services.AddSingleton<IValidateOptions<CameraOptions>, RealCameraDeadlinesValidator>();
        services.AddSingleton<IValidateOptions<QualificationOptions>, RealCameraDeadlinesValidator>();
        services.AddSingleton<IValidateOptions<OrderlyStopOptions>, RealCameraDeadlinesValidator>();
    }

    /// <summary>
    /// The board's own camera, on the still's checked numbers. It starts no program until a still is asked for.
    /// </summary>
    // It reads the still's settings alone, never the camera's ranges, whose check needs the very camera made here.
    private static RpicamCameraHardware CreateCameraHardware(IServiceProvider services) =>
        new(services.GetRequiredService<IOptions<CameraStillOptions>>().Value.ToSettings(),
            services.GetRequiredService<RpicamLimits>(), services.GetRequiredService<TimeProvider>());

    /// <summary>The tools that turn the head, for a camera that turns.</summary>
    private static void AddHeadTools(IServiceCollection services)
    {
        services.AddSingleton(CreateHeadTools);
        services.AddOptions<McpServerOptions>()
            .Configure<HeadTools>((server, headTools) => FittedParts.AddTools(server, headTools.ServerTools));
    }

    /// <summary>The head's tools, within the ranges and the deadline its checked settings give.</summary>
    private static HeadTools CreateHeadTools(IServiceProvider services)
    {
        var settings = services.GetRequiredService<IOptions<CameraOptions>>().Value;
        var camera = services.GetRequiredService<ICamera>();
        var work = services.GetRequiredService<CameraWork>();
        var calls = services.GetRequiredService<PartCalls>();
        return new HeadTools(settings.Within(camera.Reach), camera, work, calls, settings.AimDeadline);
    }

    /// <summary>
    /// The camera's picture tools, within the deadline its checked settings give, for this kind of device, with the
    /// strip its photos get.
    /// </summary>
    private static CameraTools CreateCameraTools(IServiceProvider services, DeviceProfile profile, bool isPretend)
    {
        var settings = services.GetRequiredService<IOptions<CameraOptions>>().Value;
        var camera = services.GetRequiredService<ICamera>();
        var store = services.GetRequiredService<FrameStore>();
        var address = services.GetRequiredService<FrameAddress>();
        var work = services.GetRequiredService<CameraWork>();
        var calls = services.GetRequiredService<PartCalls>();
        var pace = services.GetRequiredService<CallersPace>();
        var usual = services.GetRequiredService<IOptions<CameraStillOptions>>().Value.ToUsualPicture();
        var strip = FittedStrip.CreateStrip(services, isPretend);
        return new CameraTools(camera, store, address, work, calls, pace, settings.CaptureDeadline, profile.Turns,
            usual, strip);
    }

    /// <summary>What takes the camera's trials. The pretend camera owes none, so then it has nothing to ask.</summary>
    private static CameraTrials CreateCameraTrials(IServiceProvider services) =>
        new(ProvingIn(services), services.GetRequiredService<CameraWork>(),
            services.GetRequiredService<CameraStates>(), services.GetRequiredService<PartCalls>(),
            services.GetRequiredService<HealthRegister>(), services.GetRequiredService<IOptions<CameraOptions>>(),
            services.GetRequiredService<IOptions<RetriesOptions>>(),
            services.GetRequiredService<TimeProvider>(), services.GetRequiredService<StartupSignal>(),
            services.GetRequiredService<ILogger<CameraTrials>>());

    /// <summary>
    /// What the controller does as it enters a state, with the lights' work only when lights are fitted.
    /// </summary>
    private static ControllerActions CreateControllerActions(IServiceProvider services) =>
        new(services.GetRequiredService<HealthRegister>(), services.GetRequiredService<ControlQueue>(),
            services.GetRequiredService<IOptions<ControllerOptions>>(), services.GetRequiredService<TimeProvider>(),
            services.GetService<ControllerLights>());

    /// <summary>The work of each state, with the head's only on a device that turns.</summary>
    private static OngoingWork CreateOngoingWork(IServiceProvider services) =>
        new(services.GetService<Sweep>(), services.GetService<RecoveryReturn>(),
            services.GetRequiredService<ControlQueue>(), services.GetRequiredService<TimeProvider>(),
            services.GetRequiredService<IOptions<RetriesOptions>>(),
            services.GetRequiredService<ILogger<OngoingWork>>());

    /// <summary>The store's limits, from its checked settings.</summary>
    private static FrameLimits CreateFrameLimits(IServiceProvider services) =>
        services.GetRequiredService<IOptions<PhotosOptions>>().Value.ToLimits();

    /// <summary>The store the camera's pictures are kept in, within its limits and on the clock given.</summary>
    private static FrameStore CreateFrameStore(IServiceProvider services) =>
        new(services.GetRequiredService<FrameLimits>(), services.GetRequiredService<TimeProvider>());

    /// <summary>Where this device's pictures are read, under its id from its checked settings.</summary>
    private static FrameAddress CreateFrameAddress(IServiceProvider services) =>
        new(services.GetRequiredService<IOptions<DeviceOptions>>().Value.Id);

    /// <summary>
    /// What the camera knows of its events, for the area its checked settings say it watches. The health page hears of
    /// the newest from it.
    /// </summary>
    private static EventLedger CreateEventLedger(IServiceProvider services)
    {
        var area = services.GetRequiredService<IOptions<DeviceOptions>>().Value.Area;
        var closed = services.GetRequiredService<ClosedRequests>();
        var newestEvent = services.GetRequiredService<NewestEvent>();
        var states = services.GetRequiredService<CameraStates>();
        var logger = services.GetRequiredService<ILogger<EventLedger>>();
        var pace = services.GetRequiredService<CallersPace>();
        return new EventLedger(area, closed, newestEvent, pace, states, logger);
    }
}
