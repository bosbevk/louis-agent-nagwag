using System.Text.Json;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Drivers.InfraredLights;
using Nagwag.Devices.Emulators.Lights;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.TimedOut;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.Lights.Reporting;
using Nagwag.Devices.Service.Messages.Lights;
using Nagwag.Devices.Service.Messages.Lights.Holes;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Gate.Failures;
using Nagwag.Devices.Service.Tests.Hosting;
using Nagwag.Devices.Service.Tools;
using Nagwag.Storage.Testing;
using static Nagwag.Devices.Contract.State.OperatingState;

namespace Nagwag.Devices.Service.Tests.Lights;

/// <summary>
/// The lights' tool and reading served behind the real gates, over the real lights' driver on the pretend hardware,
/// its history installed in a fake folder and qualified, on a clock that moves only when a test moves it, with every
/// log kept. The camera's state is walked by its own inputs, with no controller to move it.
/// </summary>
internal sealed class LightsRig : IAsyncDisposable
{
    /// <summary>How long a test waits, in real time, for a call to be answered.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>The inputs that walk a camera from Boot to each state, row by row of the table.</summary>
    private static readonly Dictionary<OperatingState, StateInput[]> Walks = new()
    {
        [Boot] = [],
        [Watching] = [StateInput.PartsReady(afterFirstCheck: true)],
        [Detection] = [StateInput.PartsReady(afterFirstCheck: true), StateInput.PresenceSensed(isNewVisit: true)],
        [Verification] =
        [
            StateInput.PartsReady(afterFirstCheck: true), StateInput.PresenceSensed(isNewVisit: true),
            StateInput.Accepted(forDrivingEvent: true)
        ],
        [Tracking] =
        [
            StateInput.PartsReady(afterFirstCheck: true), StateInput.PresenceSensed(isNewVisit: true),
            StateInput.Accepted(forDrivingEvent: true), StateInput.Confirmed(forDrivingEvent: true)
        ],
        [Interaction] =
        [
            StateInput.PartsReady(afterFirstCheck: true), StateInput.PresenceSensed(isNewVisit: true),
            StateInput.Accepted(forDrivingEvent: true), StateInput.Confirmed(forDrivingEvent: true),
            StateInput.TargetInZone()
        ],
        [Recovery] =
        [
            StateInput.PartsReady(afterFirstCheck: true), StateInput.PresenceSensed(isNewVisit: true),
            StateInput.PresenceGone(drivingEventAccepted: false)
        ],
        [Alert] = [StateInput.PartsReady(afterFirstCheck: true), StateInput.AlertRequested(isNewRequest: true)],
        [Fault] = [StateInput.RequiredLost(afterFirstCheck: true)]
    };

    private readonly string _folder;
    private readonly FolderPlatform _platform;
    private readonly ILoggerFactory _factory;
    private readonly PartCalls _calls;
    private InMemoryMcp? _mcp;

    /// <summary>A rig whose history folder is made and installed, nothing qualified or served yet.</summary>
    private LightsRig(string folder, FolderPlatform platform)
    {
        _folder = folder;
        _platform = platform;
        _factory = new LoggerFactory([Logs]);
        States = new CameraStates(Clock);
        Driver = new InfraredLightsDriver(Hardware, new HistoryLocation(folder, platform.CreateWriter),
            new ProtectionLog(_factory.CreateLogger<ProtectionLog>()), Clock);
        Register = new HealthRegister(DeviceProfile.Camera, [new HealthRegister.Source(Driver, Lights)],
            _factory.CreateLogger<HealthRegister>());
        var overdue = new OverdueCalls(Clock, _factory.CreateLogger<OverdueCalls>());
        _calls = new PartCalls(Register, overdue, camera: null);
        Turn = new LightsTurn(Driver, _calls, States, _factory.CreateLogger<LightsTurn>());
    }

    /// <summary>The one part the lights answer for.</summary>
    public static IReadOnlyList<DevicePart> Lights { get; } = [DevicePart.InfraredLights];

    /// <summary>The clock the camera and the lights run on.</summary>
    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 12, 12, 21, 0, 0, TimeSpan.Zero));

    /// <summary>The pretend hardware behind the driver, which a test holds, fails or asks whether it is lit.</summary>
    public PretendLightsHardware Hardware { get; } = new();

    /// <summary>Every line logged, by every category.</summary>
    public RecordingLogs Logs { get; } = new();

    /// <summary>The camera's state, walked by the test.</summary>
    public CameraStates States { get; }

    /// <summary>The lights' real driver.</summary>
    public InfraredLightsDriver Driver { get; }

    /// <summary>The register, holding the lights alone.</summary>
    public HealthRegister Register { get; }

    /// <summary>The lights' one turn.</summary>
    public LightsTurn Turn { get; }

    /// <summary>The client connected to the lights' tool, once the rig is served.</summary>
    public McpClient Client => _mcp?.Client ?? throw new InvalidOperationException("The rig isn't served.");

    /// <summary>The lights' health as the register holds it now.</summary>
    public PartHealth LightsHealth => Register.Parts.Single(health => health.Part == DevicePart.InfraredLights);

    /// <summary>The lights' tool behind the camera's real gate and permissions, its lights qualified and ok.</summary>
    public static async Task<LightsRig> StartAsync()
    {
        var rig = await QualifiedAsync();
        var gate = rig.Gate();
        await rig.ServeAsync(filters => filters.CallToolFilters.Add(gate.Guard));
        return rig;
    }

    /// <summary>
    /// The lights' tool behind the camera's real gate, and then this one filter, which sees each call the gate let in
    /// before the tool does; its lights qualified and ok.
    /// </summary>
    public static async Task<LightsRig> StartAsync(McpRequestFilter<CallToolRequestParams, CallToolResult> inner)
    {
        var rig = await QualifiedAsync();
        var gate = rig.Gate();
        await rig.ServeAsync(filters =>
        {
            // The first filter added is the outermost, so the gate decides first and answers whatever comes back.
            filters.CallToolFilters.Add(gate.Guard);
            filters.CallToolFilters.Add(inner);
        });
        return rig;
    }

    /// <summary>Walks the camera from Boot to this state, each step a row of the table.</summary>
    public void WalkTo(OperatingState state)
    {
        foreach (var input in Walks[state])
            Assert.That(States.TryChange(input, out _), Is.True, $"{input.Kind} on the way to {state}");

        Assert.That(States.Current, Is.EqualTo(state));
    }

    /// <summary>Calls the lights' tool with these arguments, given as their JSON, as the brain would.</summary>
    public async Task<CallToolResult> CallAsync(string arguments)
    {
        var values = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(arguments)!
            .ToDictionary(pair => pair.Key, pair => (object?)pair.Value);
        var tool = DeviceTool.InfraredSetIllumination.Wire();
        return await Client.CallToolAsync(tool, values).AsTask().WaitAsync(Patience);
    }

    /// <summary>Calls the lights' tool asking for this output.</summary>
    public Task<CallToolResult> CallAsync(LightsOutput output) => CallAsync($$"""{"output":"{{output.Wire()}}"}""");

    /// <summary>The lines this category logged, with their levels.</summary>
    public IReadOnlyList<(LogLevel Level, string Text)> LinesOf<TCategory>() =>
    [
        .. Logs.Entries.Where(line => line.Category == typeof(TCategory).FullName)
            .Select(line => (line.Level, line.Text))
    ];

    /// <summary>The line the turn writes for a switch, at this level.</summary>
    public static (LogLevel Level, string Text) SwitchLine(LogLevel level, LightsOutput output) =>
        SwitchLine(level, output, LightsRequester.Caller);

    /// <summary>The line the turn writes for a switch this requester asked for, at this level.</summary>
    public static (LogLevel Level, string Text) SwitchLine(
        LogLevel level, LightsOutput output, LightsRequester requester)
    {
        var switched = new SwitchedHoles(output.Wire(), requester.Wire());
        return (level, MessageText.Format(LightsMessage.Switched, switched));
    }

    /// <summary>The words of a result, all in one.</summary>
    public static string TextOf(CallToolResult result) =>
        string.Concat(result.Content.OfType<TextContentBlock>().Select(block => block.Text));

    /// <summary>Closes the client, stops the lights' loop, and lets the folder and the logs go.</summary>
    public async ValueTask DisposeAsync()
    {
        if (_mcp is not null)
            await _mcp.DisposeAsync();
        await Driver.DisposeAsync();
        States.Dispose();
        _factory.Dispose();
        _platform.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    /// <summary>A rig whose lights are installed, qualified and checked ok.</summary>
    private static async Task<LightsRig> QualifiedAsync()
    {
        var folder = Directory.CreateTempSubdirectory("nagwag-lights-rig-").FullName;
        var platform = new FolderPlatform();
        await CameraCompositionTests.InstallAsync(folder, platform);

        var rig = new LightsRig(folder, platform);
        await rig.Driver.QualifyAsync(CancellationToken.None);
        await rig.Register.RefreshAsync(CancellationToken.None);
        Assert.That(rig.LightsHealth, Is.EqualTo(PartHealth.Ok(DevicePart.InfraredLights)));
        return rig;
    }

    /// <summary>The camera's real gate and permissions, over this rig's state and register, logging here.</summary>
    private ToolGate Gate() => new(States, CallPermissions.Camera, Register, _factory.CreateLogger<ToolGate>());

    /// <summary>Serves the lights' tool behind these filters, and their reading behind the real read gate.</summary>
    private async Task ServeAsync(Action<McpRequestFilters> filters)
    {
        var tools = new LightsTools(Turn);
        var reading = new LightsResource(Driver, _calls);
        var reads = new ReadGate(States, CallPermissions.Camera, _factory.CreateLogger<ReadGate>());
        _mcp = await InMemoryMcp.StartAsync(tools.ServerTools, [reading], filters: all =>
        {
            filters(all);
            all.ReadResourceFilters.Add(reads.Guard);
        }, logs: _factory);
    }
}
