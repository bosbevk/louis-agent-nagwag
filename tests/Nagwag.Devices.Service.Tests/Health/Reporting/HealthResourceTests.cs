using System.Text.Json;
using LouisAgent.Choices;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.State;

namespace Nagwag.Devices.Service.Tests.Health.Reporting;

/// <summary>
/// The device's health is read at nagwag://health, through a real client and server joined in memory: one JSON text
/// of the camera's state, its readiness, every part by its wire name and any held work, as they stand, with no driver
/// asked. The whole service answers it in Fault too.
/// </summary>
public class HealthResourceTests
{
    private const string Why = "InvalidOperationException: the sweep lost its place";

    /// <summary>How long a test waits for the server to answer.</summary>
    private static readonly TimeSpan Patience = CameraScenario.Patience;

    /// <summary>Every part of the camera but its thermal sensor.</summary>
    private static readonly HashSet<DevicePart> CameraWithoutTheThermalSensor =
    [
        DevicePart.CameraModule, DevicePart.FrameStore, DevicePart.HeadPosition, DevicePart.Radar,
        DevicePart.HeatSensor, DevicePart.Speaker
    ];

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
            Assert.That(ReasonOf(parts, "microphones"), Is.Not.Empty);
            Assert.That(HeldWorkIn(json), Is.EqualTo(JsonValueKind.Null).Or.EqualTo(JsonValueKind.Undefined));
        });
    }

    /// <summary>Work the controller holds is read with the state it was held in and its word of why.</summary>
    [Test]
    public async Task HeldWork_IsReadWithItsStateAndWhy()
    {
        var register = Register();
        register.MarkWorkHeld(OperatingState.Watching, Why);
        await using var mcp = await ServedAsync(register);

        var json = await ReadJsonAsync(mcp.Client);

        var held = json.GetProperty("heldWork");
        Assert.Multiple(() =>
        {
            Assert.That(held.GetProperty("state").GetString(), Is.EqualTo("watching"));
            Assert.That(held.GetProperty("error").GetString(), Is.EqualTo(Why));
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
        var register =
            new HealthRegister(DeviceProfile.Camera, CameraWithoutTheThermalSensor,
                [held, _frames, _presence, _speaker]);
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
        scenario.Register.MarkDown(DevicePart.CameraModule, "no frames from the sensor");
        await scenario.UntilAsync(OperatingState.Fault);

        var json = await ReadJsonAsync(scenario.Client);

        var parts = json.GetProperty("parts").EnumerateArray().ToList();
        Assert.Multiple(() =>
        {
            Assert.That(json.GetProperty("state").GetString(), Is.EqualTo("fault"));
            Assert.That(json.GetProperty("readiness").GetString(), Is.EqualTo("lost"));
            Assert.That(ConditionOf(parts, "camera_module"), Is.EqualTo("unavailable"));
            Assert.That(ReasonOf(parts, "camera_module"), Is.EqualTo("no frames from the sensor"));
        });
    }

    /// <summary>
    /// A register for the camera's profile, given every part but the thermal sensor, each answered for.
    /// </summary>
    private HealthRegister Register() =>
        new(DeviceProfile.Camera, CameraWithoutTheThermalSensor, [_camera, _frames, _presence, _speaker]);

    /// <summary>A server with the health resource over this register and the camera's states, and its client.</summary>
    private Task<InMemoryMcp> ServedAsync(HealthRegister register) =>
        InMemoryMcp.StartAsync([], [new HealthResource(register, _states)]);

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

    /// <summary>A part's wire name, as the reply writes it.</summary>
    private static string? NameOf(JsonElement part) => part.GetProperty("part").GetString();

    /// <summary>The condition of the part with this wire name.</summary>
    private static string? ConditionOf(IEnumerable<JsonElement> parts, string name) =>
        parts.Single(part => NameOf(part) == name).GetProperty("condition").GetString();

    /// <summary>Why the part with this wire name is as it is.</summary>
    private static string? ReasonOf(IEnumerable<JsonElement> parts, string name) =>
        parts.Single(part => NameOf(part) == name).GetProperty("reason").GetString();

    /// <summary>Whether held work is written as nothing, or left out.</summary>
    private static JsonValueKind HeldWorkIn(JsonElement json) =>
        json.TryGetProperty("heldWork", out var held) ? held.ValueKind : JsonValueKind.Undefined;
}
