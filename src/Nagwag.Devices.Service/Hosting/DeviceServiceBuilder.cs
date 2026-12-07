using System.Net;
using LouisAgent.Abstractions.Messages;
using Microsoft.AspNetCore.HostFiltering;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Speech;
using Nagwag.Devices.Contract.Thermal;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Guards;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Messages.Start;
using Nagwag.Devices.Service.Messages.Start.Holes;
using Nagwag.Devices.Service.Speech;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tools;

namespace Nagwag.Devices.Service.Hosting;

/// <summary>
/// Puts the device service together for the parts a device has: their tools over MCP at /mcp, on the loopback
/// address only. A setting that would open an address or widen the camera's range stops it here.
/// </summary>
/// <remarks>
/// Builder: the program and a test take the same steps, Create, a With for each part, then Build, and a test adds
/// its web host change between. Build refuses a service with no part, and alone writes what keeps the service safe,
/// so no caller can leave a step out or put a change after it. The service it builds owns starting and running.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0007-a-tool-call-carries-a-short-lived-token.md">decision record 0007: a tool call carries a short-lived token</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0137-a-host-composes-through-one-builder.md">the framework's ADR 0137: the shape of a builder</seealso>
public sealed class DeviceServiceBuilder
{
    /// <summary>The port the service listens on, on the loopback address.</summary>
    private const int Port = 5100;

    /// <summary>Where MCP is served.</summary>
    private const string McpPath = "/mcp";

    /// <summary>The names this machine answers to, with no port: a request addressed to any other is refused.</summary>
    private static readonly string[] LoopbackHosts = ["localhost", "127.0.0.1", "[::1]"];

    private readonly WebApplicationBuilder _web;
    private readonly DeviceProfile _profile;
    private readonly List<Action<IWebHostBuilder>> _webHostChanges = [];
    private readonly HashSet<DevicePart> _fitted = [];
    private ICamera? _camera;
    private IPresenceSensor? _presence;
    private IThermalSensor? _thermal;
    private ISpeaker? _speaker;

    /// <summary>A builder for a device of this profile, reading the program's settings.</summary>
    private DeviceServiceBuilder(WebApplicationBuilder web, DeviceProfile profile)
    {
        _web = web;
        _profile = profile;
    }

    /// <summary>Starts putting together a device of this profile, with the program's arguments.</summary>
    public static DeviceServiceBuilder Create(DeviceProfile profile, string[] args) =>
        new(WebApplication.CreateBuilder(args), profile);

    /// <summary>
    /// The camera the service turns and takes pictures with: the pretend one, or later a real one's driver.
    /// </summary>
    public DeviceServiceBuilder WithCamera(ICamera camera)
    {
        // A camera brings its module and its head, and the service keeps its pictures in a store of its own.
        _camera = camera;
        _fitted.UnionWith([DevicePart.CameraModule, DevicePart.HeadPosition, DevicePart.FrameStore]);
        return this;
    }

    /// <summary>The radar and heat sensor that say who is there: the pretend pair, or later a real one.</summary>
    public DeviceServiceBuilder WithPresenceSensor(IPresenceSensor presence)
    {
        _presence = presence;
        _fitted.UnionWith([DevicePart.Radar, DevicePart.HeatSensor]);
        return this;
    }

    /// <summary>The thermal sensor the service reads warm regions from: the pretend one, or later a real one.</summary>
    public DeviceServiceBuilder WithThermalSensor(IThermalSensor thermal)
    {
        _thermal = thermal;
        _fitted.Add(DevicePart.ThermalSensor);
        return this;
    }

    /// <summary>The speaker the service says utterances through: the pretend one, or a real one's driver.</summary>
    public DeviceServiceBuilder WithSpeaker(ISpeaker speaker)
    {
        _speaker = speaker;
        _fitted.Add(DevicePart.Speaker);
        return this;
    }

    /// <summary>
    /// Changes the web host before the service is built, such as to serve it in memory for a test. Only this project
    /// and its tests can call it, so a program using the builder can't add a listener of its own.
    /// </summary>
    internal DeviceServiceBuilder WithWebHost(Action<IWebHostBuilder> change)
    {
        _webHostChanges.Add(change);
        return this;
    }

    /// <summary>
    /// Builds the service, ready to start, or refuses a setting that would open an address or widen the range.
    /// </summary>
    public DeviceService Build()
    {
        // A device missing a part its profile needs is refused before anything is built. This checks what was given,
        // never whether it works: only its driver can say that, once the service runs.
        if (_profile.TryFindMissing(_fitted, out var missing))
            throw new InvalidOperationException(missing);

        foreach (var change in _webHostChanges)
            change(_web.WebHost);

        // A setting can hand Kestrel an address beside the code's, so one that would is refused before anything is
        // built, naming the key.
        if (LoopbackGuard.TryFindOpeningSetting(_web.Configuration, out var key))
        {
            var opening = new OpeningSettingHoles(key);
            var refusal = MessageText.Format(DeviceServiceStartMessage.OpeningSetting, opening);
            throw new InvalidOperationException(refusal);
        }

        // Only this machine may reach the service until it checks a caller's token, so the loopback address is
        // written here, where no setting can change it.
        _web.WebHost.ConfigureKestrel(kestrel =>
        {
            // Kestrel reads no settings, at start or on a reload: settings may change what the service does, never
            // where it listens.
            kestrel.Configure(new ConfigurationBuilder().Build(), reloadOnChange: false);
            kestrel.Listen(IPAddress.Loopback, Port);
            kestrel.Listen(IPAddress.IPv6Loopback, Port);
        });

        // The device's id is an option, checked as the service starts to be a plain name, since every address the
        // device hands out carries it.
        _web.Services.AddSingleton<IValidateOptions<DeviceOptions>, DeviceOptionsValidator>();
        _web.Services.AddOptions<DeviceOptions>().BindConfiguration(DeviceOptions.Section).ValidateOnStart();

        // Each request stands alone, so a call cancelled by its caller is its request aborted, which reaches the
        // part's token. The camera's state is one for the whole device, and the camera's and the speaker's turns are
        // taken under its gate. Each part given adds its own tools, and the camera its pictures' resource.
        _web.Services.AddMcpServer().WithHttpTransport(http => http.Stateless = true);
        _web.Services.AddSingleton<CameraStates>();
        if (_camera is { } camera)
            AddCamera(camera);
        if (_presence is not null || _thermal is not null)
            AddSensors();
        if (_speaker is { } speaker)
            AddSpeaker(speaker);
        AddHealth();

        // A request must be addressed to this machine by name, and one with no Host or an empty one is refused too.
        // The list is in code, and ASP.NET Core reads the AllowedHosts setting only when it is empty.
        _web.Services.Configure<HostFilteringOptions>(filter =>
        {
            filter.AllowedHosts = [.. LoopbackHosts];
            filter.AllowEmptyHosts = false;
        });

        // Nothing gets in until the service has checked where it really listens, so the gate is the first middleware,
        // closed from the start. Then a page in a browser reaches /mcp only from the service's own origin; a native
        // client sends none.
        _web.Services.AddSingleton<StartupGate>();
        var app = _web.Build();
        app.UseMiddleware<StartupGate>();
        app.UseMiddleware<OriginGuard>(LoopbackHosts, Port);
        app.MapMcp(McpPath);
        return new DeviceService(app);
    }

    /// <summary>
    /// Serves the camera: its range checked against its reach, its pictures' store, address and resource, and its
    /// tools once the range is known.
    /// </summary>
    private void AddCamera(ICamera camera)
    {
        // The camera's range is an option from its settings, checked against the camera's reach as the service
        // starts, so a range the camera can't keep stops it before it serves a call. The camera is held as a camera,
        // never as a bare pan mount, so another part that pans can't stand in for it.
        _web.Services.AddSingleton(camera);
        _web.Services.AddSingleton<IValidateOptions<CameraOptions>, CameraOptionsValidator>();
        _web.Services.AddOptions<CameraOptions>().BindConfiguration(CameraOptions.Section).ValidateOnStart();

        // The pictures are kept in one store on the system's clock, which a test may give its own first, and each is
        // read back at an address that carries the device's id.
        _web.Services.TryAddSingleton(TimeProvider.System);
        _web.Services.AddSingleton(CreateFrameStore);
        _web.Services.AddSingleton(CreateFrameAddress);
        _web.Services.AddSingleton<FrameResource>();
        _web.Services.AddSingleton<CameraWork>();
        _web.Services.AddSingleton(CreateCameraTools);
        _web.Services.AddOptions<McpServerOptions>()
            .Configure<CameraTools>((server, cameraTools) => AddTools(server, cameraTools.ServerTools));
        _web.Services.AddOptions<McpServerOptions>().Configure<FrameResource>(AddFrameResource);
    }

    /// <summary>Serves the readings of the sensors given, each only when its sensor is there.</summary>
    private void AddSensors()
    {
        var sensorTools = new SensorTools(_presence, _thermal);
        _web.Services.AddOptions<McpServerOptions>().Configure(server => AddTools(server, sensorTools.ServerTools));
    }

    /// <summary>
    /// Serves the speaker: its limits held in code, one turn for it, on the system's clock unless a test gives its own
    /// first, and its tool.
    /// </summary>
    private void AddSpeaker(ISpeaker speaker)
    {
        _web.Services.TryAddSingleton(TimeProvider.System);
        _web.Services.AddSingleton(speaker);
        _web.Services.AddSingleton(SpeechLimits.Default);
        _web.Services.AddSingleton<SpeechTurn>();
        _web.Services.AddSingleton<SpeechTools>();
        _web.Services.AddOptions<McpServerOptions>()
            .Configure<SpeechTools>((server, speechTools) => AddTools(server, speechTools.ServerTools));
    }

    /// <summary>
    /// Keeps the device's health: a register of the parts given, each answered for by its own driver, and the one way
    /// every call reaches a driver.
    /// </summary>
    private void AddHealth()
    {
        var fitted = _fitted.ToHashSet();
        _web.Services.AddSingleton(services => new HealthRegister(_profile, fitted, DriversOf(services)));
        _web.Services.AddSingleton<PartCalls>();
    }

    /// <summary>Every part given that answers its health, the camera's frame store with the camera.</summary>
    private IReadOnlyList<IReportsHealth> DriversOf(IServiceProvider services)
    {
        IReportsHealth?[] given =
        [
            _camera, _camera is null ? null : services.GetRequiredService<FrameStore>(), _presence, _thermal, _speaker
        ];
        return [.. given.OfType<IReportsHealth>()];
    }

    /// <summary>The camera's tools, within the range its checked settings give.</summary>
    private static CameraTools CreateCameraTools(IServiceProvider services)
    {
        var options = services.GetRequiredService<IOptions<CameraOptions>>().Value;
        var range = new PanLimits(options.MinDegrees, options.MaxDegrees);
        var camera = services.GetRequiredService<ICamera>();
        var store = services.GetRequiredService<FrameStore>();
        var address = services.GetRequiredService<FrameAddress>();
        var work = services.GetRequiredService<CameraWork>();
        return new CameraTools(range, camera, store, address, work);
    }

    /// <summary>The store the camera's pictures are kept in, within its own limits and on the clock given.</summary>
    private static FrameStore CreateFrameStore(IServiceProvider services) =>
        new(FrameLimits.Default, services.GetRequiredService<TimeProvider>());

    /// <summary>Where this device's pictures are read, under its id from its checked settings.</summary>
    private static FrameAddress CreateFrameAddress(IServiceProvider services) =>
        new(services.GetRequiredService<IOptions<DeviceOptions>>().Value.Id);

    /// <summary>Puts the pictures' resource in the list the MCP server offers.</summary>
    private static void AddFrameResource(McpServerOptions server, FrameResource frames)
    {
        server.ResourceCollection ??= [];
        server.ResourceCollection.Add(frames);
    }

    /// <summary>Puts a part's tools in the list the MCP server offers, beside any other part's.</summary>
    private static void AddTools(McpServerOptions server, IEnumerable<McpServerTool> tools)
    {
        server.ToolCollection ??= new McpServerPrimitiveCollection<McpServerTool>();
        foreach (var tool in tools)
            server.ToolCollection.Add(tool);
    }
}
