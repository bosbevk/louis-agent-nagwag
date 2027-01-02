using LouisAgent.Core.Mcp.Listing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Client;
using Nagwag.Bench.Testing.Eye.Calls;
using Nagwag.Bench.Testing.Stops;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Drivers.Board.Heat.Hardware;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.Noticed;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Settings.Connection;
using Nagwag.Devices.Service.State;

namespace Nagwag.Bench.Testing.Eye;

/// <summary>
/// The device service running for real on its own port, put together as its program puts it together, with pretend
/// parts a test can watch and move.
/// </summary>
public sealed class PretendEye : IAsyncDisposable
{
    /// <summary>The area it stands in.</summary>
    private const string Area = "front-yard";

    /// <summary>How long the Eye may take to do what a test waits for.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    /// <summary>
    /// The service's own settings file, which is built beside the program that holds the Eye, its area, a sweep that
    /// rests far longer than any test, so every order its head gets is a caller's, every part pretend and the bench's
    /// picture switch off, whatever the terminal the program was started in still has set.
    /// </summary>
    private static readonly string[] Settings =
    [
        $"--contentRoot={AppContext.BaseDirectory}",
        $"--Device:Area={Area}",
        "--Controller:SweepDwell=01:00:00",
        "--Composition:Camera=Pretend",
        "--Composition:Presence=Pretend",
        "--Composition:Head=Pretend",
        "--Bench:PicturesInWatching=False",
        // Only what is wrong with it is worth a line among those of whoever holds it, and a start that failed is told
        // in plain words below, not in the host's own.
        "--Logging:LogLevel:Default=Warning",
        "--Logging:LogLevel:Microsoft.Extensions.Hosting.Internal.Host=None"
    ];

    /// <summary>The setting that makes it an Eye without motors.</summary>
    private const string NoHead = "--Composition:Head=None";

    /// <summary>The bench's own switch for a picture while the camera watches, turned on.</summary>
    private const string PicturesInWatching = "--Bench:PicturesInWatching=True";

    /// <summary>The settings that allow a photo every half second, off in the service's own file.</summary>
    private static readonly string[] FastPhotos = ["--CameraFeed:KeepOpen=True", "--CameraFeed:FastPhotos=True"];

    /// <summary>What a radar that doesn't answer says of itself.</summary>
    private static readonly PartHealth BrokenRadar =
        new(DevicePart.Radar, PartCondition.Unavailable, PartReason.NoResponse);

    private readonly PretendEventFlow _flow = new();
    private readonly bool _keepsItsOwnLights;
    private readonly DeviceHost _service;
    private readonly CameraStates _states;
    private AlertRequestId _alert;

    /// <summary>An Eye put together and not started yet.</summary>
    private PretendEye(EyeScene? scene, bool keepsItsOwnLights, bool hasNoMotors, bool picturesInWatching,
        TimeProvider clock, IPiThermometer? thermometer, int? port, bool fastPhotos)
    {
        Scene = scene;
        _keepsItsOwnLights = keepsItsOwnLights;
        var pretend = hasNoMotors ? PretendCamera.WithoutMotors() : new PretendCamera();
        Camera = new CountedCamera(pretend);
        // Of a setting that stands there twice, .NET takes the last.
        string[] settings =
        [
            .. Settings,
            .. hasNoMotors ? [NoHead] : Array.Empty<string>(),
            .. picturesInWatching ? [PicturesInWatching] : Array.Empty<string>(),
            .. fastPhotos ? FastPhotos : [],
            .. port is { } own ? [$"--Connection:Port={own}"] : Array.Empty<string>()
        ];

        // Broken before the start: the Eye checks its parts then, and not again for half a minute.
        if (scene == EyeScene.RadarDown) Presence.Answer(BrokenRadar);
        Camera.KeepsTurnsUnanswered = scene == EyeScene.AnswerLost;

        // The part fitted last wins, so these take the place of the composition's own. The clock and the thermometer
        // given first stay. A stop key is left to the program that holds the Eye, or the Eye would break off before
        // the program knows why.
        var fitted = CameraComposition.Compose(settings, _flow)
            .WithWebHost(web => web.ConfigureServices(services =>
            {
                services.AddSingleton(clock).AddSingleton<IHostLifetime, KeylessLifetime>();
                services.AddSingleton<IStartupFilter>(Calls);
                if (thermometer is not null) services.AddSingleton(thermometer);
            }))
            // The service opens only a camera it knows, so with fast photos nothing stands around the pretend one.
            .WithCamera(fastPhotos ? pretend : Camera)
            .WithPresenceSensor(Presence)
            .WithSpeaker(Speaker);
        _service = (keepsItsOwnLights ? fitted : fitted.WithInfraredLights(_ => Lights)).Build();
        _states = _service.Services.GetRequiredService<CameraStates>();
    }

    /// <summary>The scene it was started in, or none.</summary>
    public EyeScene? Scene { get; }

    /// <summary>Its camera.</summary>
    public CountedCamera Camera { get; }

    /// <summary>Its radar and heat sensor.</summary>
    public CountedPresence Presence { get; } = new();

    /// <summary>Its speaker, which keeps all it was asked to say.</summary>
    public PretendSpeaker Speaker { get; } = new();

    /// <summary>Its lights, unless it keeps its own.</summary>
    public CountedLights Lights { get; } = new();

    /// <summary>Every call of its tools.</summary>
    public ToolCalls Calls { get; } = new();

    /// <summary>Where it serves its tools, read from the port it really listens on.</summary>
    public Uri Address { get; private set; } = null!;

    /// <summary>The state the camera is in now; once the Eye has stopped, the last one it was in.</summary>
    public OperatingState State => _states.Current;

    /// <summary>How long it lets one of its parts take over a health check, by its own clock.</summary>
    public TimeSpan CheckDeadline =>
        _service.Services.GetRequiredService<IOptions<HealthOptions>>().Value.CheckDeadline;

    /// <summary>What decides whether its service's host hears a stop key, read from the host as it was built.</summary>
    public IHostLifetime HostLifetime => _service.Services.GetRequiredService<IHostLifetime>();

    /// <summary>How each of its parts is, as its service knows it now.</summary>
    private IReadOnlyList<PartHealth> Parts => _service.Services.GetRequiredService<HealthRegister>().Parts;

    /// <summary>
    /// Starts an Eye and waits until every part is checked and it stands in its scene. It fails when it doesn't, and
    /// when the port is taken, rather than let a test talk to somebody else's Eye.
    /// </summary>
    /// <param name="scene">What it stands in once this is done. With none it only watches.</param>
    /// <param name="keepsItsOwnLights">
    /// Whether it keeps the lights the service fits, as the plain pretend Eye does, in place of the counted ones.
    /// </param>
    /// <param name="clock">The clock it runs on. With none it is the computer's own.</param>
    /// <param name="thermometer">
    /// What says how warm its chip is. With none it is the real one, which finds no chip on an ordinary computer.
    /// </param>
    /// <param name="hasNoMotors">Whether it is an Eye without motors, whose camera can't turn.</param>
    /// <param name="picturesInWatching">Whether it takes a caller's picture while it only watches too.</param>
    /// <param name="port">The port it listens on, such as a <see cref="Ports.FreePort"/>. With none it is 5100.</param>
    /// <param name="fastPhotos">
    /// Whether a program may have a photo every half second. Its camera then counts nothing, and has its own pictures.
    /// </param>
    public static async Task<PretendEye> StartAsync(EyeScene? scene = null, bool keepsItsOwnLights = false,
        TimeProvider? clock = null, IPiThermometer? thermometer = null, bool hasNoMotors = false,
        bool picturesInWatching = false, int? port = null, bool fastPhotos = false)
    {
        var eye = new PretendEye(scene, keepsItsOwnLights, hasNoMotors, picturesInWatching,
            clock ?? TimeProvider.System, thermometer, port, fastPhotos);
        try
        {
            await eye.StartServiceAsync();
            await eye.EnterSceneAsync();
            return eye;
        }
        catch
        {
            // It may have the port by now, which the next Eye needs.
            await eye.DisposeAsync();
            throw;
        }
    }

    /// <summary>The hash a person would accept for these of its tools, worked out from what it lists now.</summary>
    public static async Task<string> HashOfAsync(Uri address, IReadOnlyCollection<string> tools)
    {
        var http = new HttpClientTransportOptions { Endpoint = address };
        await using var client = await McpClient.CreateAsync(new HttpClientTransport(http));

        var listed = await client.ListToolsAsync();
        return ServerToolsHash.Of(listed.Select(tool => tool.ProtocolTool), tools).Value;
    }

    /// <summary>Has the radar see someone, and waits until the camera has noticed.</summary>
    public async Task NoticeSomeoneAsync()
    {
        // The radar alone, so the camera stays in Detection, where it holds its head still.
        Presence.Sense(new PresenceReading(new RadarReading(true, 4), new HeatReading(false)));

        await UntilAsync(() => State == OperatingState.Detection, "The camera's notice of someone");
    }

    /// <summary>
    /// Has the camera notice someone and the event flow confirm it, and waits until the camera follows them. In that
    /// state nobody may read its sensors.
    /// </summary>
    public async Task TrackSomeoneAsync()
    {
        await NoticeSomeoneAsync();
        var newest = _service.Services.GetRequiredService<NewestEvent>();
        await UntilAsync(() => newest.In(State) is not null, "The event of the one it noticed");
        var noticed = newest.In(State)!.EventId;

        _flow.Send(new FlowInput.EventOutcome(noticed, Area, OutcomeKind.Accepted));
        await UntilAsync(() => State == OperatingState.Verification, "The closer look");
        _flow.Send(new FlowInput.EventOutcome(noticed, Area, OutcomeKind.Confirmed));
        await UntilAsync(() => State == OperatingState.Tracking, "The following");
    }

    /// <summary>Has the event flow ask for an alert, a state the Eye may speak in, and waits until it is on.</summary>
    public async Task RaiseAlertAsync()
    {
        _alert = AlertRequestId.New();
        var alert = new FlowInput.AlertControl(_alert, AlertControlKind.Request);
        _flow.Send(alert);

        await UntilAsync(() => State == OperatingState.Alert, "The alert");
    }

    /// <summary>Has the event flow clear the alert it raised last, and waits until it is over.</summary>
    public async Task ClearAlertAsync()
    {
        var cleared = new FlowInput.AlertControl(_alert, AlertControlKind.Clear);
        _flow.Send(cleared);

        await UntilAsync(() => State != OperatingState.Alert, "The alert's end");
    }

    /// <summary>Stops the Eye and lets its port go, as a pulled plug would.</summary>
    public ValueTask DisposeAsync() => _service.DisposeAsync();

    /// <summary>Starts its service, and waits until the camera watches with every part checked.</summary>
    private async Task StartServiceAsync()
    {
        try
        {
            await _service.StartAsync();
        }
        catch (IOException taken)
        {
            var port = _service.Services.GetRequiredService<IOptions<ConnectionOptions>>().Value.Port;
            Assert.Fail($"Port {port} is taken: close your service or tunnel. {taken.Message}");
        }

        var listens = _service.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!;
        // It listens on the loopback address twice, once for each version of IP; either one is this Eye.
        Address = new Uri(new Uri(listens.Addresses.First()), "mcp");

        await UntilAsync(IsWatchingWithEveryPartChecked, "The Eye's first health check, with its lights put out,");
    }

    /// <summary>Has happen what its scene needs, and fails when it doesn't stand in that scene afterwards.</summary>
    private async Task EnterSceneAsync()
    {
        if (Scene is EyeScene.SomeoneNoticed or EyeScene.AnswerLost) await NoticeSomeoneAsync();

        // Read back, so a scene that was never set up can't be taken for one that was.
        Assert.That(FindScene(), Is.EqualTo(Scene ?? EyeScene.NobodyThere), "The scene the Eye stands in");
    }

    /// <summary>
    /// The scene its service, its radar's health and its camera add up to now, whatever it was started in.
    /// </summary>
    private EyeScene? FindScene() => (State, Parts.Contains(BrokenRadar), Camera.KeepsTurnsUnanswered) switch
    {
        (OperatingState.Detection, false, false) => EyeScene.SomeoneNoticed,
        (OperatingState.Detection, false, true) => EyeScene.AnswerLost,
        (OperatingState.Watching, false, false) => EyeScene.NobodyThere,
        (OperatingState.Watching, true, false) => EyeScene.RadarDown,
        _ => null
    };

    /// <summary>
    /// Whether the camera watches, every part has had its first check, and the counted lights had their own order to go
    /// out.
    /// </summary>
    private bool IsWatchingWithEveryPartChecked() =>
        State == OperatingState.Watching && (_keepsItsOwnLights || Lights.Orders > 0) &&
        Parts.All(part => part.Reason != PartReason.NotCheckedYet);

    /// <summary>Waits until this holds, and fails naming it when it never does.</summary>
    private static async Task UntilAsync(Func<bool> holds, string what)
    {
        using var patience = new CancellationTokenSource(Patience);
        while (!holds())
        {
            if (patience.IsCancellationRequested)
                Assert.Fail($"{what} never came in {Patience}.");
            await Task.Delay(TimeSpan.FromMilliseconds(10), CancellationToken.None);
        }
    }
}
