using System.Diagnostics.CodeAnalysis;
using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Contract.Speech;
using Nagwag.Devices.Contract.Stopping;
using Nagwag.Devices.Contract.Thermal;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.InfraredLights;
using Nagwag.Devices.Drivers.Presence;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.Noticed;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Health.TimedOut;
using Nagwag.Devices.Service.Hosting.Fitting;
using Nagwag.Devices.Service.Hosting.Fitting.Warmth;
using Nagwag.Devices.Service.Hosting.Qualification;
using Nagwag.Devices.Service.Hosting.Stopping;
using Nagwag.Devices.Service.Messages.Start;
using Nagwag.Devices.Service.Messages.Start.Holes;
using Nagwag.Devices.Service.Presence;
using Nagwag.Devices.Service.Speech;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tools;

namespace Nagwag.Devices.Service.Hosting;

/// <summary>
/// The parts fitted to a device of this profile, as the builder was given them, and what each brings to the service:
/// its tools, its settings, its store and its health.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0137-a-host-composes-through-one-builder.md">the framework's ADR 0137: the shape of a builder</seealso>
internal sealed class FittedParts(DeviceProfile profile)
{
    private FittedDriver? _camera;
    private FittedDriver? _presence;
    private IThermalSensor? _thermal;
    private ISpeaker? _speaker;
    private IEventFlow? _flow;
    private FittedDriver? _lights;

    /// <summary>Every part fitted so far: the parts of every driver given.</summary>
    public IReadOnlySet<DevicePart> Parts => Fittings().SelectMany(fitting => fitting.Parts).ToHashSet();

    /// <summary>
    /// A camera runs its states on its events' outcomes, so it can't go without the flow that brings them.
    /// </summary>
    public bool CameraLacksEventFlow => _camera is not null && _flow is null;

    /// <summary>Whether the board's flow is the pretend one; a device given no flow has none that is.</summary>
    public bool FlowIsPretend => _flow is PretendEventFlow;

    /// <summary>Whether any driver given turns the head with a real motor.</summary>
    public bool HasARealMotor =>
        Fittings().Any(fitting => fitting.Driver is { } driver && TurnsAHead(driver, fitting.Parts));

    /// <summary>
    /// Whether a driver of this type turns the head with a real motor, which any driver in the drivers' project that
    /// answers for the head is taken to do.
    /// </summary>
    internal static bool TurnsAHead(Type driver, IReadOnlyList<DevicePart> parts)
    {
        // This camera answers for its head and has no motor to turn it.
        if (driver == typeof(CameraDriver))
            return false;

        return RunsARealPart(driver) && parts.Contains(DevicePart.HeadPosition);
    }

    /// <summary>
    /// Finds the real parts fitted beside a flow that isn't the pretend one, and says which they are, so what a real
    /// part says, or fails to say, never reaches a house.
    /// </summary>
    public bool TryFindRealPartsBesideAnotherFlow([NotNullWhen(true)] out string? refusal)
    {
        IReadOnlyList<DevicePart> real =
        [
            .. Fittings()
                .Where(fitting => fitting.Driver is { } driver && RunsARealPart(driver))
                .SelectMany(fitting => fitting.Parts)
        ];
        if (FlowIsPretend || real.Count == 0)
        {
            refusal = null;
            return false;
        }

        var parts = new RealPartsWithoutPretendFlowHoles(HealthLines.Named(real));
        refusal = MessageText.Format(DeviceServiceStartMessage.RealPartsWithoutPretendFlow, parts);
        return true;
    }

    /// <summary>
    /// Fits the camera as it was given, with its module and any head it has, and the store the service keeps its
    /// pictures in. The container never lets it go.
    /// </summary>
    public void FitCamera(ICamera camera) => _camera = new(ServiceDescriptor.Singleton(camera), camera.GetType());

    /// <summary>
    /// Fits the camera behind a driver the container makes once the service's log, settings and clock exist, over
    /// hardware the container makes and lets go.
    /// </summary>
    public void FitCamera<TCamera>(Func<CameraInputs, TCamera> make)
        where TCamera : ICamera =>
        _camera = new(
            ServiceDescriptor.Singleton<ICamera>(services => make(FittedCamera.InputsIn(services))), typeof(TCamera));

    /// <summary>Fits the radar and the heat sensor as they were given, which the container never lets go.</summary>
    public void FitPresenceSensor(IPresenceSensor presence) =>
        _presence = new(ServiceDescriptor.Singleton(presence), presence.GetType());

    /// <summary>
    /// Fits the radar and the heat sensor behind a driver the container makes once the service's log, settings and
    /// clock exist, and lets go when it is disposed.
    /// </summary>
    public void FitPresenceSensor<TPresence>(Func<IServiceProvider, TPresence> make)
        where TPresence : IPresenceSensor =>
        _presence = new(ServiceDescriptor.Singleton<IPresenceSensor>(services => make(services)), typeof(TPresence));

    /// <summary>Fits the thermal sensor.</summary>
    public void FitThermalSensor(IThermalSensor thermal) => _thermal = thermal;

    /// <summary>Fits the speaker.</summary>
    public void FitSpeaker(ISpeaker speaker) => _speaker = speaker;

    /// <summary>Fits the flow the camera reads its events' outcomes and the alert's controls from.</summary>
    public void FitEventFlow(IEventFlow flow) => _flow = flow;

    /// <summary>Fits the infrared lights, made by the container once the service's log and settings exist.</summary>
    public void FitInfraredLights<TLights>(Func<IServiceProvider, TLights> make)
        where TLights : IInfraredLights =>
        _lights = new(ServiceDescriptor.Singleton<IInfraredLights>(services => make(services)), typeof(TLights));

    /// <summary>
    /// Registers what each fitted part brings, each only when it was fitted, and the health of all of them, kept by
    /// this device's profile and served beside the parts it runs as pretend.
    /// </summary>
    public void Register(IServiceCollection services, IReadOnlyList<DevicePart> pretendParts)
    {
        if (_camera is { } camera)
            FittedCamera.AddCamera(services, camera.Service, profile);
        if (_camera is not null && _flow is { } flow)
            FittedCamera.AddController(services, flow, profile);
        if (_presence is not null || _thermal is not null)
            FittedSensors.Register(services, _presence?.Service, _thermal);
        if (_speaker is { } speaker)
            AddSpeaker(services, speaker);
        if (_lights is { } lights)
            FittedLights.Register(services, lights.Service);
        AddHealth(services, pretendParts);
        StartAndStop.Register(services, QualifyingIn, StoppingIn);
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

    /// <summary>Every driver given that runs work of its own the device's stop must end, with its parts.</summary>
    private IReadOnlyList<StoppingDriver> StoppingIn(IServiceProvider services) =>
    [
        .. Fittings()
            .Select(fitting => fitting.DriverIn(services) is IStops driver
                ? new StoppingDriver(driver, fitting.Parts)
                : null)
            .OfType<StoppingDriver>()
    ];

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
    /// every call reaches a driver, and the health served for reading, with the parts the device runs as pretend, how
    /// the bench's picture switch stands, the newest event, none on a device with no camera, and the device's warmth.
    /// </summary>
    private void AddHealth(IServiceCollection services, IReadOnlyList<DevicePart> pretendParts)
    {
        services.AddSingleton(provider =>
            new HealthRegister(profile, SourcesOf(provider), provider.GetRequiredService<ILogger<HealthRegister>>()));
        services.AddSingleton<OverdueCalls>();
        services.AddSingleton(provider => new PartCalls(provider.GetRequiredService<HealthRegister>(),
            provider.GetRequiredService<OverdueCalls>(), FittedCamera.ProvingIn(provider)));
        services.AddSingleton<NewestEvent>();
        FittedThermometer.Register(services);
        services.AddSingleton(provider => new HealthResource(provider.GetRequiredService<HealthRegister>(),
            provider.GetRequiredService<CameraStates>(), provider.GetRequiredService<NewestEvent>(), pretendParts,
            provider.GetRequiredService<PictureSwitch>().State, provider.GetRequiredService<EyeWarmth>()));
        services.AddOptions<McpServerOptions>().Configure<HealthResource>(AddResource);

        // The register is checked again every refresh period on the device's clock, a period the clock can make, and
        // .NET's health checks read it as it stands, with no publisher and no endpoint of their own.
        services.AddSingleton<IValidateOptions<HealthOptions>, HealthOptionsValidator>();
        services.AddOptions<HealthOptions>().BindConfiguration(HealthOptions.Section).ValidateOnStart();
        services.AddHostedService<HealthRefresher>();

        // The presence read's deadline is checked as the service starts whether or not the sensors are fitted, so a
        // setting the clock can't keep is never found out later.
        services.AddSingleton<IValidateOptions<PresenceOptions>, PresenceOptionsValidator>();
        services.AddOptions<PresenceOptions>().BindConfiguration(PresenceOptions.Section).ValidateOnStart();
        services.AddHealthChecks().AddCheck<RegisterHealthCheck>(RegisterHealthCheck.Name);
    }

    /// <summary>
    /// Every driver given, each with the parts it answers for and its health check held to the check's deadline, for
    /// the device's health.
    /// </summary>
    private IReadOnlyList<HealthRegister.Source> SourcesOf(IServiceProvider services)
    {
        var overdue = services.GetRequiredService<OverdueCalls>();
        var deadline = services.GetRequiredService<IOptions<HealthOptions>>().Value.CheckDeadline;
        return
        [
            .. Fittings().Select(fitting => new HealthRegister.Source(
                new BoundedHealthCheck(fitting.DriverIn(services), fitting.Parts, overdue, deadline), fitting.Parts))
        ];
    }

    /// <summary>
    /// Each driver given, with the parts it answers for, said once: the parts fitted and the health's sources are
    /// both read from here, so they can't drift apart. The camera's frame store comes with the camera.
    /// </summary>
    private IEnumerable<Fitting> Fittings()
    {
        Fitting[] all =
        [
            new(_camera?.Driver, services => services.GetRequiredService<ICamera>(), profile.CameraParts),
            new(_camera is null ? null : typeof(FrameStore), services => services.GetRequiredService<FrameStore>(),
                [DevicePart.FrameStore]),
            new(_presence?.Driver, services => services.GetRequiredService<IPresenceSensor>(), IPresenceSensor.Parts),
            new(_thermal?.GetType(), _ => _thermal!, [DevicePart.ThermalSensor]),
            new(_speaker?.GetType(), _ => _speaker!, [DevicePart.Speaker]),
            new(_lights?.Driver, services => services.GetRequiredService<IInfraredLights>(),
                [DevicePart.InfraredLights])
        ];
        return all.Where(fitting => fitting.IsGiven);
    }

    /// <summary>Whether a driver of this type runs real hardware, as every one in the drivers' project does.</summary>
    private static bool RunsARealPart(Type driver)
    {
        // The lights' driver is let off alone, while the only hardware there is for it is pretend.
        if (driver == typeof(InfraredLightsDriver))
            return false;

        return driver.Assembly == typeof(PresenceSensorDriver).Assembly;
    }

    /// <summary>Puts a resource in the list the MCP server offers, beside any other.</summary>
    internal static void AddResource(McpServerOptions server, McpServerResource resource)
    {
        server.ResourceCollection ??= [];
        server.ResourceCollection.Add(resource);
    }

    /// <summary>Puts a part's tools in the list the MCP server offers, beside any other part's.</summary>
    internal static void AddTools(McpServerOptions server, IEnumerable<McpServerTool> tools)
    {
        server.ToolCollection ??= [];
        foreach (var tool in tools)
            server.ToolCollection.Add(tool);
    }

    /// <summary>A driver as it was given: how the container holds it, and its own type, whoever makes it.</summary>
    private sealed record FittedDriver(ServiceDescriptor Service, Type Driver);

    /// <summary>
    /// A driver's own type, or none when it wasn't given, where it is found once the services are built, and its
    /// parts.
    /// </summary>
    private sealed record Fitting(
        Type? Driver,
        Func<IServiceProvider, IReportsHealth> DriverIn,
        IReadOnlyList<DevicePart> Parts)
    {
        /// <summary>Whether the device was given this driver.</summary>
        public bool IsGiven => Driver is not null;
    }
}
