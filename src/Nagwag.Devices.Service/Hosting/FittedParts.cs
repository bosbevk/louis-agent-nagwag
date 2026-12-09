using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Contract.Speech;
using Nagwag.Devices.Contract.Thermal;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Control.Events;
using Nagwag.Devices.Service.Control.Presence;
using Nagwag.Devices.Service.Control.Work;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Hosting.Qualification;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.Presence;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.Speech;
using Nagwag.Devices.Service.Tools;

namespace Nagwag.Devices.Service.Hosting;

/// <summary>
/// The parts fitted to this device, as the builder was given them, and what each brings to the service: its tools,
/// its settings, its store and its health.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0137-a-host-composes-through-one-builder.md">the framework's ADR 0137: the shape of a builder</seealso>
internal sealed class FittedParts
{
    private ICamera? _camera;
    private IPresenceSensor? _presence;
    private IThermalSensor? _thermal;
    private ISpeaker? _speaker;
    private IEventFlow? _flow;
    private Func<IServiceProvider, IInfraredLights>? _lights;

    /// <summary>Every part fitted so far: the parts of every driver given.</summary>
    public IReadOnlySet<DevicePart> Parts => Fittings().SelectMany(fitting => fitting.Parts).ToHashSet();

    /// <summary>
    /// A camera runs its states on its events' outcomes, so it can't go without the flow that brings them.
    /// </summary>
    public bool CameraLacksEventFlow => _camera is not null && _flow is null;

    /// <summary>
    /// Fits the camera, with its module and its head, and the store the service keeps its pictures in.
    /// </summary>
    public void FitCamera(ICamera camera) => _camera = camera;

    /// <summary>Fits the radar and the heat sensor.</summary>
    public void FitPresenceSensor(IPresenceSensor presence) => _presence = presence;

    /// <summary>Fits the thermal sensor.</summary>
    public void FitThermalSensor(IThermalSensor thermal) => _thermal = thermal;

    /// <summary>Fits the speaker.</summary>
    public void FitSpeaker(ISpeaker speaker) => _speaker = speaker;

    /// <summary>Fits the flow the camera reads its events' outcomes and the alert's controls from.</summary>
    public void FitEventFlow(IEventFlow flow) => _flow = flow;

    /// <summary>Fits the infrared lights, made by the container once the service's log and settings exist.</summary>
    public void FitInfraredLights(Func<IServiceProvider, IInfraredLights> make) => _lights = make;

    /// <summary>
    /// Registers what each fitted part brings, each only when it was fitted, and the health of all of them, kept by
    /// this device's profile.
    /// </summary>
    public void Register(IServiceCollection services, DeviceProfile profile)
    {
        if (_camera is { } camera)
            AddCamera(services, camera);
        if (_camera is not null && _flow is { } flow)
            AddController(services, flow);
        if (_presence is not null || _thermal is not null)
            AddSensors(services);
        if (_speaker is { } speaker)
            AddSpeaker(services, speaker);
        if (_lights is { } lights)
            AddLights(services, lights);
        AddHealth(services, profile);
        AddQualification(services);
    }

    /// <summary>
    /// Holds the lights, made by the factory given, with the log their notes go to and the settings that say where
    /// their history lives; and the inhibit, which a device with no lights answers with nothing.
    /// </summary>
    private static void AddLights(IServiceCollection services, Func<IServiceProvider, IInfraredLights> lights)
    {
        services.AddOptions<LightsOptions>().BindConfiguration(LightsOptions.Section);
        services.AddSingleton<ProtectionLog>();
        services.AddSingleton(lights);
    }

    /// <summary>
    /// Qualifies, at the start, each driver given that must prove itself, within a deadline the device's clock can
    /// make; and holds the lights' inhibit for a start that won't run.
    /// </summary>
    private void AddQualification(IServiceCollection services)
    {
        services.AddSingleton<IValidateOptions<QualificationOptions>, QualificationOptionsValidator>();
        services.AddOptions<QualificationOptions>().BindConfiguration(QualificationOptions.Section).ValidateOnStart();
        services.AddSingleton(provider => new StartupQualification(
            QualifyingIn(provider), provider.GetRequiredService<PartCalls>(),
            provider.GetRequiredService<HealthRegister>(),
            provider.GetRequiredService<IOptions<QualificationOptions>>(), provider.GetRequiredService<TimeProvider>(),
            provider.GetRequiredService<ILogger<StartupQualification>>()));
        services.AddSingleton(provider => new LightsInhibit(
            provider.GetService<IInfraredLights>(), provider.GetRequiredService<PartCalls>()));
    }

    /// <summary>Every driver given that must prove itself at the start, with the parts it answers for.</summary>
    private IReadOnlyList<QualifyingDriver> QualifyingIn(IServiceProvider services) =>
    [
        .. Fittings()
            .Select(fitting => fitting.DriverIn(services) is IQualifies driver
                ? new QualifyingDriver(driver, fitting.Parts)
                : null)
            .OfType<QualifyingDriver>()
    ];

    /// <summary>
    /// Serves the camera: its range checked against its reach, its pictures' store, address and resource, and its
    /// tools once the range is known.
    /// </summary>
    private static void AddCamera(IServiceCollection services, ICamera camera)
    {
        // The camera's ranges are an option from its settings, checked against the camera's reach as the service
        // starts, so a range the camera can't keep stops it before it serves a call; the settings bind themselves,
        // strictly. The camera is held as a camera, never as a bare aim mount, so another part that turns can't
        // stand in for it.
        services.AddSingleton(camera);
        services.AddSingleton<IValidateOptions<CameraOptions>, CameraOptionsValidator>();
        CameraOptions.AddTo(services).ValidateOnStart();

        // The numbers the camera's controller runs by are checked as the service starts too, against the camera's
        // range and the radar's own reach. A camera's profile always brings the presence sensor.
        services.AddSingleton<IValidateOptions<ControllerOptions>, ControllerOptionsValidator>();
        services.AddOptions<ControllerOptions>().BindConfiguration(ControllerOptions.Section).ValidateOnStart();

        // The pictures are kept in one store on the device's clock, and each is read back at an address that carries
        // the device's id.
        services.AddSingleton(CreateFrameStore);
        services.AddSingleton(CreateFrameAddress);
        services.AddSingleton<FrameResource>();
        services.AddSingleton<CameraWork>();
        services.AddSingleton(CreateCameraTools);
        services.AddOptions<McpServerOptions>()
            .Configure<CameraTools>((server, cameraTools) => AddTools(server, cameraTools.ServerTools));
        services.AddOptions<McpServerOptions>().Configure<FrameResource>(AddResource);
    }

    /// <summary>
    /// Runs the camera's states: the flow it reads, and opens again when it's lost, what it knows of its events, its
    /// one queue of inputs, the actions each state takes, the work each state does with the head, the presence it
    /// samples, and the controller that reads them all once the service has started.
    /// </summary>
    private static void AddController(IServiceCollection services, IEventFlow flow)
    {
        services.AddSingleton(flow);
        services.AddSingleton<FlowReader>();
        services.AddSingleton<ClosedRequests>();
        services.AddSingleton(CreateEventLedger);
        services.AddSingleton<ControlQueue>();
        services.AddSingleton<ControllerActions>();
        services.AddSingleton<HeadTurns>();
        services.AddSingleton<Sweep>();
        services.AddSingleton<RecoveryReturn>();
        services.AddSingleton<OngoingWork>();
        services.AddSingleton<PresenceSampler>();
        services.AddHostedService<CameraController>();
    }

    /// <summary>Serves the readings of the sensors given, each only when its sensor is there.</summary>
    private void AddSensors(IServiceCollection services)
    {
        // The presence sensor is held for whoever else reads it: the controller's numbers are checked against its
        // reach, and its sampler reads it.
        if (_presence is { } presence)
            services.AddSingleton(presence);

        // Each half of presence is answered as the register holds its sensor, through the one filter the controller's
        // sampler reads by too, so the tools are built once it exists.
        services.AddSingleton<PresenceEvidence>();
        services.AddSingleton(provider =>
            new SensorTools(_presence, _thermal, provider.GetRequiredService<PresenceEvidence>(),
                provider.GetRequiredService<PartCalls>()));
        services.AddOptions<McpServerOptions>()
            .Configure<SensorTools>((server, sensorTools) => AddTools(server, sensorTools.ServerTools));
    }

    /// <summary>
    /// Serves the speaker: its limits held in code, one turn for it on the device's clock, and its tool.
    /// </summary>
    private static void AddSpeaker(IServiceCollection services, ISpeaker speaker)
    {
        services.AddSingleton(speaker);
        services.AddSingleton(SpeechLimits.Default);
        services.AddSingleton<SpeechTurn>();
        services.AddSingleton<SpeechTools>();
        services.AddOptions<McpServerOptions>()
            .Configure<SpeechTools>((server, speechTools) => AddTools(server, speechTools.ServerTools));
    }

    /// <summary>
    /// Keeps the device's health: a register of the parts given, each answered for by its own driver, the one way
    /// every call reaches a driver, and the health served for reading.
    /// </summary>
    private void AddHealth(IServiceCollection services, DeviceProfile profile)
    {
        services.AddSingleton(provider =>
            new HealthRegister(profile, SourcesOf(provider), provider.GetRequiredService<ILogger<HealthRegister>>()));
        services.AddSingleton<PartCalls>();
        services.AddSingleton<HealthResource>();
        services.AddOptions<McpServerOptions>().Configure<HealthResource>(AddResource);

        // The register is checked again every refresh period on the device's clock, a period the clock can make, and
        // .NET's health checks read it as it stands, with no publisher and no endpoint of their own.
        services.AddSingleton<IValidateOptions<HealthOptions>, HealthOptionsValidator>();
        services.AddOptions<HealthOptions>().BindConfiguration(HealthOptions.Section).ValidateOnStart();
        services.AddHostedService<HealthRefresher>();
        services.AddHealthChecks().AddCheck<RegisterHealthCheck>(RegisterHealthCheck.Name);
    }

    /// <summary>Every driver given, each with the parts it answers for, for the device's health.</summary>
    private IReadOnlyList<HealthRegister.Source> SourcesOf(IServiceProvider services) =>
        [.. Fittings().Select(fitting => new HealthRegister.Source(fitting.DriverIn(services), fitting.Parts))];

    /// <summary>
    /// Each driver given, with the parts it answers for, said once: the parts fitted and the health's sources are
    /// both read from here, so they can't drift apart. The camera's frame store comes with the camera.
    /// </summary>
    private IEnumerable<Fitting> Fittings()
    {
        Fitting[] all =
        [
            new(_camera is not null, _ => _camera!, [DevicePart.CameraModule, DevicePart.HeadPosition]),
            new(_camera is not null, services => services.GetRequiredService<FrameStore>(), [DevicePart.FrameStore]),
            new(_presence is not null, _ => _presence!, IPresenceSensor.Parts),
            new(_thermal is not null, _ => _thermal!, [DevicePart.ThermalSensor]),
            new(_speaker is not null, _ => _speaker!, [DevicePart.Speaker]),
            new(_lights is not null, services => services.GetRequiredService<IInfraredLights>(),
                [DevicePart.InfraredLights])
        ];
        return all.Where(fitting => fitting.IsGiven);
    }

    /// <summary>The camera's tools, within the ranges its checked settings give.</summary>
    private static CameraTools CreateCameraTools(IServiceProvider services)
    {
        var ranges = services.GetRequiredService<IOptions<CameraOptions>>().Value.ToReach();
        var camera = services.GetRequiredService<ICamera>();
        var store = services.GetRequiredService<FrameStore>();
        var address = services.GetRequiredService<FrameAddress>();
        var work = services.GetRequiredService<CameraWork>();
        var calls = services.GetRequiredService<PartCalls>();
        return new CameraTools(ranges, camera, store, address, work, calls);
    }

    /// <summary>The store the camera's pictures are kept in, within its own limits and on the clock given.</summary>
    private static FrameStore CreateFrameStore(IServiceProvider services) =>
        new(FrameLimits.Default, services.GetRequiredService<TimeProvider>());

    /// <summary>Where this device's pictures are read, under its id from its checked settings.</summary>
    private static FrameAddress CreateFrameAddress(IServiceProvider services) =>
        new(services.GetRequiredService<IOptions<DeviceOptions>>().Value.Id);

    /// <summary>What the camera knows of its events, for the area its checked settings say it watches.</summary>
    private static EventLedger CreateEventLedger(IServiceProvider services)
    {
        var area = services.GetRequiredService<IOptions<DeviceOptions>>().Value.Area;
        var closed = services.GetRequiredService<ClosedRequests>();
        var logger = services.GetRequiredService<ILogger<EventLedger>>();
        return new EventLedger(area, closed, logger);
    }

    /// <summary>Puts a resource in the list the MCP server offers, beside any other.</summary>
    private static void AddResource(McpServerOptions server, McpServerResource resource)
    {
        server.ResourceCollection ??= [];
        server.ResourceCollection.Add(resource);
    }

    /// <summary>Puts a part's tools in the list the MCP server offers, beside any other part's.</summary>
    private static void AddTools(McpServerOptions server, IEnumerable<McpServerTool> tools)
    {
        server.ToolCollection ??= [];
        foreach (var tool in tools)
            server.ToolCollection.Add(tool);
    }

    /// <summary>A driver, whether it was given, where it is found once the services are built, and its parts.</summary>
    private sealed record Fitting(
        bool IsGiven,
        Func<IServiceProvider, IReportsHealth> DriverIn,
        IReadOnlyList<DevicePart> Parts);
}
