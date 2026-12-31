using System.Net;
using LouisAgent.Abstractions.Messages;
using Microsoft.AspNetCore.HostFiltering;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Console;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Contract.Speech;
using Nagwag.Devices.Contract.Stopping;
using Nagwag.Devices.Contract.Thermal;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Gpio;
using Nagwag.Devices.Drivers.InfraredLights;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Drivers.Presence.Hardware.Serial;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Guards;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Hosting.Composition;
using Nagwag.Devices.Service.Hosting.Fitting;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.Messages.Start;
using Nagwag.Devices.Service.Presence;
using Nagwag.Devices.Service.Presence.Wiring;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.Settings.Connection;
using Nagwag.Devices.Service.Settings.Logging;
using Nagwag.Devices.Service.State;
using Nagwag.Storage;

namespace Nagwag.Devices.Service.Hosting;

/// <summary>
/// Puts the device host together for the parts a device has: their tools over MCP at /mcp, on the loopback
/// address only. A setting that would open an address or widen the camera's range stops it here.
/// </summary>
/// <remarks>
/// Builder: the program and a test take the same steps, Create, a With for each part, then Build, and a test adds
/// its web host change between. Build refuses a host with no part, and alone writes what keeps the service safe,
/// so no caller can leave a step out or put a change after it. The host it builds owns starting and running.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0007-a-tool-call-carries-a-short-lived-token.md">decision record 0007: a tool call carries a short-lived token</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0137-a-host-composes-through-one-builder.md">the framework's ADR 0137: the shape of a builder</seealso>
public sealed class DeviceHostBuilder
{
    /// <summary>Where MCP is served.</summary>
    private const string McpPath = "/mcp";

    /// <summary>
    /// The most bytes one call may have. The largest any tool has a use for is 200 characters to say, each a whole
    /// family of emoji written out as numbers, about 23,000 bytes.
    /// </summary>
    private const int LargestCallBytes = 64 * 1024;

    /// <summary>The names this machine answers to, with no port: a request addressed to any other is refused.</summary>
    private static readonly string[] LoopbackHosts = ["localhost", "127.0.0.1", "[::1]"];

    private readonly WebApplicationBuilder _web;
    private readonly DeviceProfile _profile;
    private readonly List<Action<IWebHostBuilder>> _webHostChanges = [];
    private readonly FittedParts _parts;
    private Func<DurableWriter> _historyWriter = DurableWriter.Create;
    private Func<TimeSpan, ISensorLines> _presenceLines = GpioLines.Create;
    private Func<string, IRadarSerialPort> _radarPort = name => new SerialRadarPort(name);
    private FittedComposition? _composition;

    /// <summary>A builder for a device of this profile, reading the program's settings.</summary>
    private DeviceHostBuilder(WebApplicationBuilder web, DeviceProfile profile)
    {
        _web = web;
        _profile = profile;
        _parts = new FittedParts(profile);
    }

    /// <summary>Starts putting together a device of this profile, with the program's arguments.</summary>
    public static DeviceHostBuilder Create(DeviceProfile profile, string[] args) =>
        new(DeviceWebHost.CreateBuilder(args), profile);

    /// <summary>
    /// Starts putting together the kind of device its own settings choose, with the program's arguments, and hands
    /// back what they chose, for its composition to fit the parts by.
    /// </summary>
    internal static DeviceHostBuilder Create(string[] args, out CompositionOptions chosen)
    {
        // The choices are read once, from the very settings the service runs with, so what it composes is what it
        // says; a word or a key the settings don't know stops it here, before anything is built.
        var web = DeviceWebHost.CreateBuilder(args);
        chosen = CompositionOptions.From(web.Configuration);
        return new DeviceHostBuilder(web, chosen.ToProfile());
    }

    /// <summary>The settings the service will run with, for a test to give its own before Build.</summary>
    internal IConfiguration Configuration => _web.Configuration;

    /// <summary>
    /// The camera the service turns and takes pictures with: the pretend one, or a real one's driver.
    /// </summary>
    public DeviceHostBuilder WithCamera(ICamera camera)
    {
        _parts.FitCamera(camera);
        return this;
    }

    /// <summary>
    /// The camera behind a real one's driver, made by this once the service's log, settings and clock exist, over the
    /// board's camera. The driver takes no picture until it is qualified, and the device's stop ends its work.
    /// </summary>
    public DeviceHostBuilder WithCamera<TCamera>(Func<CameraInputs, TCamera> make)
        where TCamera : ICamera, IQualifies, IStops
    {
        _parts.FitCamera(make);
        return this;
    }

    /// <summary>The radar and heat sensor that say who is there: the pretend pair, or later a real one.</summary>
    public DeviceHostBuilder WithPresenceSensor(IPresenceSensor presence)
    {
        _parts.FitPresenceSensor(presence);
        return this;
    }

    /// <summary>
    /// The radar and heat sensor behind the driver that watches them, made by this once the service's log, settings
    /// and clock exist, over the lines and the serial port the wiring settings name. The driver touches nothing until
    /// it is qualified, and the device's stop ends its work.
    /// </summary>
    public DeviceHostBuilder WithPresenceSensor<TPresence>(Func<PresenceInputs, TPresence> make)
        where TPresence : IPresenceSensor, IQualifies, IStops
    {
        _parts.FitPresenceSensor<TPresence>(services => make(PresenceInputsIn(services)));
        return this;
    }

    /// <summary>The thermal sensor the service reads warm regions from: the pretend one, or later a real one.</summary>
    public DeviceHostBuilder WithThermalSensor(IThermalSensor thermal)
    {
        _parts.FitThermalSensor(thermal);
        return this;
    }

    /// <summary>The speaker the service says utterances through: the pretend one, or a real one's driver.</summary>
    public DeviceHostBuilder WithSpeaker(ISpeaker speaker)
    {
        _parts.FitSpeaker(speaker);
        return this;
    }

    /// <summary>
    /// The flow a camera reads its events' outcomes and the alert's controls from: the pretend one, or later the
    /// siren's board's.
    /// </summary>
    public DeviceHostBuilder WithEventFlow(IEventFlow flow)
    {
        _parts.FitEventFlow(flow);
        return this;
    }

    /// <summary>
    /// The infrared lights, behind the driver that protects them, made by this once the service's log, settings and
    /// clock exist. The driver is made before the start's checks and touches nothing until it is qualified.
    /// </summary>
    public DeviceHostBuilder WithInfraredLights<TLights>(Func<LightsInputs, TLights> make)
        where TLights : IInfraredLights, IQualifies
    {
        _parts.FitInfraredLights(services => make(LightsInputsIn(services)));
        return this;
    }

    /// <summary>
    /// How the device was put together, such as which of its parts are pretend, for its health to say. Only this
    /// project can give it, so a device put together by hand names no pretend part.
    /// </summary>
    internal DeviceHostBuilder WithComposition(FittedComposition composition)
    {
        _composition = composition;
        return this;
    }

    /// <summary>
    /// Gives the lights' history another writer, such as a test's fake folder. Only this project and its tests can
    /// call it, so the program always writes through the durable write of the machine it runs on.
    /// </summary>
    internal DeviceHostBuilder WithHistoryWriter(Func<DurableWriter> writer)
    {
        _historyWriter = writer;
        return this;
    }

    /// <summary>
    /// Gives the camera's driver other hardware, such as a test's pretend one. Only this project and its tests can
    /// call it, so the program always takes pictures with the board's own camera.
    /// </summary>
    internal DeviceHostBuilder WithCameraHardware(Func<ICameraHardware> hardware)
    {
        _web.Services.AddSingleton<ICameraHardware>(_ => hardware());
        return this;
    }

    /// <summary>
    /// Gives the presence driver other lines, such as a test's pretend ones, made with how long letting them go may
    /// take. Only this project and its tests can call it, so the program always reads the board's own pins.
    /// </summary>
    internal DeviceHostBuilder WithPresenceLines(Func<TimeSpan, ISensorLines> lines)
    {
        _presenceLines = lines;
        return this;
    }

    /// <summary>
    /// Gives the presence driver another serial port for the radar, such as a test's pretend one. Only this project and
    /// its tests can call it, so the program always talks to the port its wiring names.
    /// </summary>
    internal DeviceHostBuilder WithRadarPort(Func<string, IRadarSerialPort> port)
    {
        _radarPort = port;
        return this;
    }

    /// <summary>
    /// Changes the web host before the service is built, such as to serve it in memory for a test. Only this project
    /// and its tests can call it, so a program using the builder can't add a listener of its own.
    /// </summary>
    internal DeviceHostBuilder WithWebHost(Action<IWebHostBuilder> change)
    {
        _webHostChanges.Add(change);
        return this;
    }

    /// <summary>
    /// Builds the host, ready to start, or refuses a setting that would open an address or widen the range.
    /// </summary>
    public DeviceHost Build()
    {
        // A device missing a part its profile needs is refused before anything is built. This checks what was given,
        // never whether it works: only its driver can say that, once the service runs.
        if (_profile.TryFindMissing(_parts.Parts, out var missing))
            throw new InvalidOperationException(missing);

        // A camera runs its states on its events' outcomes too, so one with no flow to read them from is refused.
        if (_parts.CameraLacksEventFlow)
            throw new InvalidOperationException(MessageText.Template(DeviceServiceStartMessage.EventFlowMissing));

        // Until N2.2.1.8, decision record 0004 lets a real driver run only by its exceptions, each beside the pretend
        // event flow, so it is checked here, on the parts the builder ends with, whatever order they were given in.
        if (_parts.TryFindRealPartsBesideAnotherFlow(out var realParts))
            throw new InvalidOperationException(realParts);

        foreach (var change in _webHostChanges)
            change(_web.WebHost);

        // Before anything is built, we refuse a setting that would open an address, and one of ours that is null, that
        // nothing takes, or that is one value where a group belongs.
        OwnSettings.Check(_web.Configuration);

        // Only this machine may reach the service until it checks a caller's token, so the loopback address is
        // written here, where no setting can change it. A setting names the port on it and nothing more.
        ConnectionOptions.AddTo(_web.Services);
        _web.WebHost.ConfigureKestrel(kestrel =>
        {
            // Kestrel reads no settings itself, at start or on a reload, so none can hand it another address. The
            // port is asked for as the server is made, and one outside its range stops the start here.
            kestrel.Configure(new ConfigurationBuilder().Build(), reloadOnChange: false);

            // A larger call is turned away before a tool reads it, since reading one costs many times its size in
            // memory. Kestrel's own limit is about 30 MB, far too much for the small computer in an Eye.
            kestrel.Limits.MaxRequestBodySize = LargestCallBytes;

            var port = kestrel.ApplicationServices.GetRequiredService<IOptions<ConnectionOptions>>().Value.Port;
            kestrel.Listen(IPAddress.Loopback, port);
            kestrel.Listen(IPAddress.IPv6Loopback, port);
        });

        // The device's id is an option, checked as the service starts to be a plain name, since every address the
        // device hands out carries it.
        _web.Services.AddSingleton<IValidateOptions<DeviceOptions>, DeviceOptionsValidator>();
        _web.Services.AddOptions<DeviceOptions>().BindConfiguration(DeviceOptions.Section).ValidateOnStart();

        // Each request stands alone, so a call cancelled by its caller is its request aborted, which reaches the
        // part's token. The camera's state is one for the whole device, on the system's clock unless a test gives its
        // own first, and the camera's and the speaker's turns are taken under its gate. Each part given adds its own
        // tools, the camera its pictures' resource, and every device its health's.
        _web.Services.AddMcpServer().WithHttpTransport(http => http.Stateless = true);

        // A hosted part that fails, such as the camera's controller, stops the whole service, so it never serves
        // tools under a state that no longer moves. It is written here, after every change a test or a setting made.
        _web.Services.Configure<HostOptions>(host =>
            host.BackgroundServiceExceptionBehavior = BackgroundServiceExceptionBehavior.StopHost);

        // A log nobody reads must never hold a sensor's loop, so a full queue drops the line and says how many. It is
        // written here, where no setting can change it, and a setting can only make the queue shorter, since one with
        // no end would fill the memory and drop nothing.
        _web.Services.PostConfigure<ConsoleLoggerOptions>(LogQueue.Hold);

        _web.Services.TryAddSingleton(TimeProvider.System);
        _web.Services.AddSingleton<CameraStates>();
        // The presence lines are the container's, made only when a real presence driver asks for them, so nothing
        // opens a pin for a pretend sensor, and the container lets them go.
        var presenceLines = _presenceLines;
        _web.Services.AddSingleton<ISensorLines>(services => presenceLines(StartAndStop.PinReleaseIn(services)));
        // The composition is handed down as a value, never put in the container: health serves its pretend parts, and
        // a device put together by hand has none.
        _parts.Register(_web.Services, _web.Configuration, _composition?.PretendParts ?? []);

        // Every tool call and every resource read passes a gate first, set by the parts the builder ends with.
        CallGates.Register(_web.Services, _web.Configuration, _parts);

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
        _web.Services.AddSingleton<StartupSignal>();
        _web.Services.AddSingleton<StartupGate>();
        var app = _web.Build();
        app.UseMiddleware<StartupGate>();
        // The names go in as one argument: bare, each would be taken for an argument of its own.
        app.UseMiddleware<OriginGuard>((object)LoopbackHosts);
        FittedParts.CarryAnswers(app);
        app.MapMcp(McpPath);
        return new DeviceHost(app, _profile, _composition);
    }

    /// <summary>
    /// What the lights' driver is made with: the service's log for its notes, the history folder its settings name
    /// with the writer for it, asked for only once qualification saves, and the device's clock.
    /// </summary>
    private LightsInputs LightsInputsIn(IServiceProvider services)
    {
        var folder = services.GetRequiredService<IOptions<LightsOptions>>().Value.HistoryFolder;
        var history = new HistoryLocation(folder, _historyWriter);
        return new LightsInputs(services.GetRequiredService<ProtectionLog>(), history,
            services.GetRequiredService<TimeProvider>());
    }

    /// <summary>
    /// What the presence driver is made with: the lines on the pins its wiring names and the port it names, the
    /// limits the start's checks read too, the service's log for its notes, and the device's clock.
    /// </summary>
    private PresenceInputs PresenceInputsIn(IServiceProvider services)
    {
        // The wiring is read first, so a bad one is refused in its own words before a line is made. The lines are
        // asked of the container before the driver exists, so the container lets them go after it.
        var wiring = services.GetRequiredService<IOptions<PresenceWiringOptions>>().Value;
        var lines = services.GetRequiredService<ISensorLines>();
        var heatSensorLine = lines.TakeLine(wiring.HeatSensorPin);
        var radarOutLine = lines.TakeLine(wiring.RadarOutPin);
        var radarPort = _radarPort(wiring.RadarPortName);
        return new PresenceInputs(heatSensorLine, radarOutLine, radarPort,
            services.GetRequiredService<PresenceLimits>(), services.GetRequiredService<PresenceLog>(),
            services.GetRequiredService<TimeProvider>());
    }
}
