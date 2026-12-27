using System.Diagnostics;
using System.Text.Json;
using LouisAgent.Choices;
using Microsoft.Extensions.Logging.Abstractions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Service.Control.Work.Failures;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.Noticed;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Health.Fakes;
using Nagwag.Devices.Service.Tests.State;
using Nagwag.Devices.Service.Tests.Tools.Fakes;

namespace Nagwag.Devices.Service.Tests.Health.Reporting;

/// <summary>
/// The device's health is read at nagwag://health, through a real client and server joined in memory: one JSON text
/// of the camera's state, its readiness, every part by its wire name and any held work, as they stand, with no driver
/// asked. The whole service answers it in Fault too.
/// </summary>
public class HealthResourceTests
{
    /// <summary>A driver's message that would leak a file's path and the device's name, and forge a log line.</summary>
    private const string Leaky =
        "lost /var/lib/nagwag/head.cal on camera-07.farm.local\r\nfail: forged line\e[2J";

    /// <summary>How long a test waits for the server to answer.</summary>
    private static readonly TimeSpan Patience = CameraScenario.Patience;

    private PretendCamera _camera = null!;
    private PretendPresenceSensor _presence = null!;
    private PretendSpeaker _speaker = null!;
    private FrameStore _frames = null!;
    private CameraStates _states = null!;

    /// <summary>A camera's pretend parts, all ok, a frame store of its own, and its states, in Boot.</summary>
    [SetUp]
    public void SetUp()
    {
        _camera = new PretendCamera();
        _presence = new PretendPresenceSensor();
        _speaker = new PretendSpeaker();
        _frames = new FrameStore(FrameLimits.Default, TimeProvider.System);
        _states = new CameraStates(TimeProvider.System);
    }

    /// <summary>The frame store's timer and the states' gate go with them.</summary>
    [TearDown]
    public void TearDown()
    {
        _frames.Dispose();
        _states.Dispose();
    }

    /// <summary>The server lists the health at its address, under its contract name, written as JSON.</summary>
    [Test]
    public async Task TheHealth_IsListed_AtItsAddress()
    {
        await using var mcp = await ServedAsync(Register());

        var listed = await mcp.Client.ListResourcesAsync().AsTask().WaitAsync(Patience);

        var health = listed.Single(resource => resource.Uri == HealthResource.Address);
        Assert.Multiple(() =>
        {
            Assert.That(health.Name, Is.EqualTo("health"));
            Assert.That(health.MimeType, Is.EqualTo("application/json"));
        });
    }

    /// <summary>
    /// A read answers one JSON text at the health's address: the camera's state, its readiness, and every part in the
    /// inventory's order, each by its wire name with its condition and why, a part not fitted and one with no driver
    /// among them.
    /// </summary>
    [Test]
    public async Task AReading_IsOneJsonText_OfTheStateTheReadinessAndEveryPart()
    {
        var register = Register();
        await register.RefreshAsync(CancellationToken.None);
        await using var mcp = await ServedAsync(register);

        var text = await ReadTextAsync(mcp.Client);

        var json = JsonElement.Parse(text.Text);
        var parts = json.GetProperty("parts").EnumerateArray().ToList();
        Assert.Multiple(() =>
        {
            Assert.That(text.Uri, Is.EqualTo(HealthResource.Address));
            Assert.That(text.MimeType, Is.EqualTo("application/json"));
            Assert.That(json.GetProperty("state").GetString(), Is.EqualTo("boot"));
            Assert.That(json.GetProperty("readiness").GetString(), Is.EqualTo("ready"));
            Assert.That(parts.Select(NameOf), Is.EqualTo(Enum.GetValues<DevicePart>().Select(part => part.Wire())));
            Assert.That(ConditionOf(parts, "camera_module"), Is.EqualTo("ok"));
            Assert.That(ConditionOf(parts, "thermal_sensor"), Is.EqualTo("not_fitted"));
            Assert.That(ConditionOf(parts, "microphones"), Is.EqualTo("not_monitored"));
            Assert.That(ReasonOf(parts, "microphones"), Is.EqualTo("no_driver"));
            Assert.That(ReasonOf(parts, "thermal_sensor"), Is.EqualTo("not_fitted"));
            Assert.That(ReasonOf(parts, "camera_module"), Is.Null);
            Assert.That(HeldWorkIn(json), Is.EqualTo(JsonValueKind.Null).Or.EqualTo(JsonValueKind.Undefined));
        });
    }

    /// <summary>Work the controller holds is read with the state it was held in and its failure's code.</summary>
    [Test]
    public async Task HeldWork_IsReadWithItsStateAndItsCode()
    {
        var register = Register();
        register.MarkWorkHeld(OperatingState.Watching, WorkFailure.ControllerWorkFailed);
        await using var mcp = await ServedAsync(register);

        var json = await ReadJsonAsync(mcp.Client);

        var held = json.GetProperty("heldWork");
        Assert.Multiple(() =>
        {
            Assert.That(held.GetProperty("state").GetString(), Is.EqualTo("watching"));
            Assert.That(held.GetProperty("error").GetString(), Is.EqualTo("controller_work_failed"));
        });
    }

    /// <summary>
    /// A head whose driver fails with a message holding a path, a host's name, line breaks and a forged log line is
    /// held, by the whole service, as the camera operation's code alone: none of the message reaches the health the
    /// board reads.
    /// </summary>
    [Test]
    public async Task AFailingHead_IsReadAsItsCodeAlone_WithNoneOfItsMessage()
    {
        var camera = new FailingCamera(failure: () => new InvalidOperationException(Leaky));
        await using var scenario = new CameraScenario(camera);
        await scenario.StartWatchingAsync();
        for (var second = 0; second < 30 && scenario.Register.HeldWork is null; second++)
            await scenario.PassTimeAsync(TimeSpan.FromSeconds(1));

        var text = (await ReadTextAsync(scenario.Client)).Text;

        var held = JsonElement.Parse(text).GetProperty("heldWork");
        Assert.Multiple(() =>
        {
            Assert.That(held.GetProperty("state").GetString(), Is.EqualTo("watching"));
            Assert.That(held.GetProperty("error").GetString(), Is.EqualTo(WorkFailure.CameraOperationFailed.Wire()));
            Assert.That(text, Does.Not.Contain("/var/lib/nagwag"));
            Assert.That(text, Does.Not.Contain("camera-07.farm.local"));
            Assert.That(text, Does.Not.Contain("forged"));
            Assert.That(text, Does.Not.Contain(nameof(InvalidOperationException)));
            Assert.That(text, Does.Not.Contain(nameof(HeadTurnFailedException)));
        });
    }

    /// <summary>
    /// A read only reports what the register holds: a driver whose check would never answer isn't asked, and its
    /// parts are read as not checked yet.
    /// </summary>
    [Test]
    public async Task AReading_AsksNoDriver()
    {
        var held = new HeldHealthDriver();
        var register = Register(held);
        await using var mcp = await ServedAsync(register);

        var json = await ReadJsonAsync(mcp.Client);

        var parts = json.GetProperty("parts").EnumerateArray().ToList();
        Assert.Multiple(() =>
        {
            Assert.That(held.Asked, Is.Zero);
            Assert.That(json.GetProperty("readiness").GetString(), Is.EqualTo("waiting"));
            Assert.That(ConditionOf(parts, "camera_module"), Is.EqualTo("unavailable"));
        });
    }

    /// <summary>
    /// The whole service answers its health in Fault, when nothing else may be read: the state, the camera lost, and
    /// the part that took it there with why.
    /// </summary>
    [Test]
    public async Task TheService_AnswersItsHealth_InFault()
    {
        await using var scenario = new CameraScenario();
        await scenario.StartWatchingAsync();
        scenario.Register.MarkDown(DevicePart.CameraModule, PartReason.NoResponse);
        await scenario.UntilAsync(OperatingState.Fault);

        var json = await ReadJsonAsync(scenario.Client);

        var parts = json.GetProperty("parts").EnumerateArray().ToList();
        Assert.Multiple(() =>
        {
            Assert.That(json.GetProperty("state").GetString(), Is.EqualTo("fault"));
            Assert.That(json.GetProperty("readiness").GetString(), Is.EqualTo("lost"));
            Assert.That(ConditionOf(parts, "camera_module"), Is.EqualTo("unavailable"));
            Assert.That(ReasonOf(parts, "camera_module"), Is.EqualTo("no_response"));
        });
    }

    /// <summary>
    /// In the whole service, a camera whose health check throws leaves its two parts as they stood and shows them, and
    /// only them, unseen by the health check, while the camera goes on watching.
    /// </summary>
    [Test]
    public async Task TheService_ShowsACameraWhoseCheckThrows_AsUnseen_ItsPartsAsTheyStood()
    {
        var camera = new UncheckableCamera();
        await using var scenario = new CameraScenario(camera);
        await scenario.StartWatchingAsync();

        camera.Health.FailWith(new InvalidOperationException(Leaky));
        await scenario.PassTimeAsync(new HealthOptions().RefreshPeriod);
        var json = await UntilUnseenAsync(scenario.Client);

        var parts = json.GetProperty("parts").EnumerateArray().ToList();
        var unseen = json.GetProperty("monitoring").EnumerateArray().ToList();
        Assert.Multiple(() =>
        {
            Assert.That(json.GetProperty("state").GetString(), Is.EqualTo("watching"));
            Assert.That(ConditionOf(parts, "camera_module"), Is.EqualTo("ok"));
            Assert.That(unseen.Select(fault => fault.GetProperty("monitor").GetString()),
                Is.EqualTo((string[])["health_check_failed"]));
            Assert.That(unseen.SelectMany(fault => fault.GetProperty("parts").EnumerateArray())
                .Select(part => part.GetString()), Is.EqualTo((string[])["camera_module", "head_position"]));
        });
    }

    /// <summary>
    /// Every reason travels in the health by its own code, the one the contract names it by: each is read back as
    /// written for a part whose driver set it.
    /// </summary>
    [TestCase(PartReason.NoResponse)]
    [TestCase(PartReason.BadReadings)]
    [TestCase(PartReason.PositionLost)]
    [TestCase(PartReason.Overheated)]
    [TestCase(PartReason.HardwareFault)]
    public async Task EachReason_IsReadAsItsCode(PartReason reason)
    {
        var register = Register();
        register.MarkDown(DevicePart.Radar, reason);
        await using var mcp = await ServedAsync(register);

        var json = await ReadJsonAsync(mcp.Client);

        var parts = json.GetProperty("parts").EnumerateArray().ToList();
        Assert.That(ReasonOf(parts, "radar"), Is.EqualTo(reason.Wire()));
    }

    /// <summary>
    /// Each way of watching that fails travels by its own code, with the parts it can't see by theirs, and none fails
    /// until one does.
    /// </summary>
    [Test]
    public async Task AFailingWatch_IsReadAsItsCode_WithItsPartsCodes()
    {
        var register = Register();
        await using var mcp = await ServedAsync(register);
        var before = await ReadJsonAsync(mcp.Client);

        register.MarkMonitoringFailed(MonitoringKind.PresenceSampling, [DevicePart.Radar, DevicePart.HeatSensor]);
        var json = await ReadJsonAsync(mcp.Client);

        var fault = json.GetProperty("monitoring").EnumerateArray().Single();
        Assert.Multiple(() =>
        {
            Assert.That(before.GetProperty("monitoring").GetArrayLength(), Is.Zero);
            Assert.That(fault.GetProperty("monitor").GetString(), Is.EqualTo("presence_sampling_failed"));
            Assert.That(fault.GetProperty("parts").EnumerateArray().Select(part => part.GetString()),
                Is.EqualTo((string[])["radar", "heat_sensor"]));
        });
    }

    /// <summary>
    /// A driver's fault with words that hold a path, a host's name and a forged log line marks its part down, by the
    /// whole service, with the fault's code alone: none of its words reach the health the board reads.
    /// </summary>
    [Test]
    public async Task ADriversFault_IsReadAsItsCodeAlone_WithNoneOfItsWords()
    {
        var camera = new FailingCamera(failure: () =>
            new PartFailedException(DevicePart.HeadPosition, PartReason.PositionLost, Leaky));
        await using var scenario = new CameraScenario(camera);
        await scenario.StartWatchingAsync();
        for (var second = 0; second < 30 && scenario.States.Current != OperatingState.Fault; second++)
            await scenario.PassTimeAsync(TimeSpan.FromSeconds(1));

        var text = (await ReadTextAsync(scenario.Client)).Text;

        var parts = JsonElement.Parse(text).GetProperty("parts").EnumerateArray().ToList();
        Assert.Multiple(() =>
        {
            Assert.That(ReasonOf(parts, "head_position"), Is.EqualTo("position_lost"));
            Assert.That(text, Does.Not.Contain("head.cal").And.Not.Contain("camera-07").And.Not.Contain("forged"));
        });
    }

    /// <summary>A reading names the parts the device runs as pretend, as given, each by its wire name.</summary>
    [Test]
    public async Task AReading_NamesThePretendParts_AsGiven()
    {
        await using var mcp = await ServedAsync(Register(),
            [DevicePart.CameraModule, DevicePart.Radar, DevicePart.BoardLink]);

        var json = await ReadJsonAsync(mcp.Client);

        Assert.That(PretendPartsIn(json), Is.EqualTo((string[])["camera_module", "radar", "board_link"]));
    }

    /// <summary>A device with no pretend part says so with an empty list, never by leaving the list out.</summary>
    [Test]
    public async Task NoPretendPart_IsWrittenAsAnEmptyList()
    {
        await using var mcp = await ServedAsync(Register());

        var json = await ReadJsonAsync(mcp.Client);

        Assert.That(PretendPartsIn(json), Is.EqualTo(Array.Empty<string>()));
    }

    /// <summary>A reading says how the bench's picture switch stands, as given, by its wire name.</summary>
    [Test]
    public async Task AReading_SaysHowThePictureSwitchStands([Values] SwitchState pictures)
    {
        await using var mcp = await ServedAsync(Register(), [], pictures);

        var json = await ReadJsonAsync(mcp.Client);

        Assert.That(json.GetProperty("picturesInWatching").GetString(), Is.EqualTo(pictures.Wire()));
    }

    /// <summary>
    /// The pretend list stands beside the health and changes nothing in it: the readiness and every part read the
    /// same with a list as without one.
    /// </summary>
    [Test]
    public async Task ThePretendList_ChangesNeitherTheReadinessNorAnyPart()
    {
        var register = Register();
        await register.RefreshAsync(CancellationToken.None);
        await using var without = await ServedAsync(register);
        await using var with = await ServedAsync(register, [DevicePart.Radar, DevicePart.HeatSensor]);

        var plain = await ReadJsonAsync(without.Client);
        var listed = await ReadJsonAsync(with.Client);

        Assert.Multiple(() =>
        {
            Assert.That(listed.GetProperty("readiness").GetString(),
                Is.EqualTo(plain.GetProperty("readiness").GetString()));
            Assert.That(listed.GetProperty("parts").GetRawText(), Is.EqualTo(plain.GetProperty("parts").GetRawText()));
        });
    }

    /// <summary>
    /// A register for the camera's profile, given every part but the thermal sensor, each answered for.
    /// </summary>
    private HealthRegister Register() => Register(_camera);

    /// <summary>The same register, its camera's two parts answered for by this driver.</summary>
    private HealthRegister Register(IReportsHealth camera)
    {
        HealthRegister.Source[] sources =
        [
            new(camera, [DevicePart.CameraModule, DevicePart.HeadPosition]),
            new(_frames, [DevicePart.FrameStore]),
            new(_presence, [DevicePart.Radar, DevicePart.HeatSensor]),
            new(_speaker, [DevicePart.Speaker])
        ];
        return new HealthRegister(DeviceProfile.Camera, sources, NullLogger<HealthRegister>.Instance);
    }

    /// <summary>
    /// A server with the health resource over this register and the camera's states, with no pretend part, and its
    /// client.
    /// </summary>
    private Task<InMemoryMcp> ServedAsync(HealthRegister register) => ServedAsync(register, []);

    /// <summary>
    /// The same server, its device running these parts as pretend and its picture switch standing like this, with no
    /// event opened yet.
    /// </summary>
    private Task<InMemoryMcp> ServedAsync(HealthRegister register, IReadOnlyList<DevicePart> pretendParts,
        SwitchState pictures = SwitchState.Off)
    {
        var health = new HealthResource(register, _states, new NewestEvent(), pretendParts, pictures,
            PiWarmth.Pretend());
        return InMemoryMcp.StartAsync([], [health]);
    }

    /// <summary>Reads the health, which must be one text.</summary>
    private static async Task<TextResourceContents> ReadTextAsync(McpClient client)
    {
        var read = await client.ReadResourceAsync(HealthResource.Address).AsTask().WaitAsync(Patience);
        Assert.That(read.Contents, Has.Count.EqualTo(1), "The health is one item");
        Assert.That(read.Contents[0], Is.TypeOf<TextResourceContents>(), "The health is text");
        return (TextResourceContents)read.Contents[0];
    }

    /// <summary>Reads the health, and parses its text as JSON.</summary>
    private static async Task<JsonElement> ReadJsonAsync(McpClient client) =>
        JsonElement.Parse((await ReadTextAsync(client)).Text);

    /// <summary>
    /// The health, read again until a way of watching fails, or as it stands once the test's patience runs out, so a
    /// refresh that never shows one fails on the test's own assertion.
    /// </summary>
    private static async Task<JsonElement> UntilUnseenAsync(McpClient client)
    {
        var patience = Stopwatch.StartNew();
        var json = await ReadJsonAsync(client);
        while (json.GetProperty("monitoring").GetArrayLength() == 0 && patience.Elapsed < Patience)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(20));
            json = await ReadJsonAsync(client);
        }

        return json;
    }

    /// <summary>A part's wire name, as the reply writes it.</summary>
    private static string? NameOf(JsonElement part) => part.GetProperty("part").GetString();

    /// <summary>The condition of the part with this wire name.</summary>
    private static string? ConditionOf(IEnumerable<JsonElement> parts, string name) =>
        parts.Single(part => NameOf(part) == name).GetProperty("condition").GetString();

    /// <summary>Why the part with this wire name is as it is.</summary>
    private static string? ReasonOf(IEnumerable<JsonElement> parts, string name) =>
        parts.Single(part => NameOf(part) == name).GetProperty("reason").GetString();

    /// <summary>The pretend parts' wire names, or nothing when the reply has no list of them.</summary>
    internal static string?[]? PretendPartsIn(JsonElement json) =>
        json.TryGetProperty("pretendParts", out var parts) && parts.ValueKind == JsonValueKind.Array
            ? [.. parts.EnumerateArray().Select(part => part.GetString())]
            : null;

    /// <summary>Whether held work is written as nothing, or left out.</summary>
    private static JsonValueKind HeldWorkIn(JsonElement json) =>
        json.TryGetProperty("heldWork", out var held) ? held.ValueKind : JsonValueKind.Undefined;
}
