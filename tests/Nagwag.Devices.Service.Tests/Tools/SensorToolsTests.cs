using System.Text.Json;
using LouisAgent.Abstractions.Messages;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Thermal;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.Gate.Holes;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Gate;
using Nagwag.Devices.Service.Tests.Tools.Fakes;
using Nagwag.Devices.Service.Tools;

namespace Nagwag.Devices.Service.Tests.Tools;

/// <summary>
/// The sensors' two readings, listed and called through a real MCP client on the pretend sensors. Each answers a
/// typed record as structured content, with the same JSON as text, and nothing sensed is a reading, not an error.
/// </summary>
public class SensorToolsTests
{
    private const string GetPresence = "motion_get_presence";
    private const string GetHotspots = "thermal_get_hotspots";

    /// <summary>A ticket a reading is let in under: a reading takes no turn, so any ticket will do.</summary>
    private static readonly StateTicket AnyTicket =
        new(1, OperatingState.Watching, DateTimeOffset.UnixEpoch, CancellationToken.None);

    /// <summary>How long a test waits for what the server does on its own, such as a cancellation arriving.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Both tools are listed under their titles: each only looks, destroys nothing, reads the same twice, and reads
    /// the world outside; and each says its answer is a JSON object.
    /// </summary>
    [TestCase(GetPresence, "motion.get_presence")]
    [TestCase(GetHotspots, "thermal.get_hotspots")]
    public async Task EachReading_IsListed_WithItsTitleHintsAndAnObjectSchema(string name, string title)
    {
        await using var mcp = await ServedAsync(new PretendPresenceSensor(), new PretendThermalSensor());

        var tools = await mcp.Client.ListToolsAsync();
        var tool = tools.SingleOrDefault(listed => listed.Name == name);

        Assert.That(tool, Is.Not.Null, $"{name} isn't listed");
        var hints = tool!.ProtocolTool.Annotations;
        var schema = tool.ProtocolTool.OutputSchema;
        Assert.Multiple(() =>
        {
            Assert.That(tool.ProtocolTool.Title, Is.EqualTo(title));
            Assert.That(hints?.ReadOnlyHint, Is.True);
            Assert.That(hints?.DestructiveHint, Is.False);
            Assert.That(hints?.IdempotentHint, Is.True);
            Assert.That(hints?.OpenWorldHint, Is.True);
            Assert.That(schema?.GetProperty("type").GetString(), Is.EqualTo("object"));
        });
    }

    /// <summary>
    /// What the sensor sensed comes back as the reading's record, the radar and the heat sensor as two parts and no
    /// verdict of their own, and the same JSON comes as text for a client that reads only text.
    /// </summary>
    [Test]
    public async Task APresenceReading_IsAnsweredAsItsRecord_TheRadarAndTheHeatApart()
    {
        var presence = new PretendPresenceSensor();
        var sensed = new PresenceReading(new RadarReading(true, 7.5), new HeatReading(false));
        presence.Sense(sensed);
        await using var mcp = await ServedAsync(presence, new PretendThermalSensor());

        var result = await CallAsync(mcp.Client, GetPresence);

        var structured = result.StructuredContent;
        Assert.That(result.IsError, Is.Not.True);
        Assert.That(structured, Is.Not.Null);
        Assert.That(structured!.Value.EnumerateObject().Select(part => part.Name),
            Is.EqualTo(new[] { "radar", "heat" }));
        Assert.That(structured.Value.Deserialize<PresenceReading>(McpJsonUtilities.DefaultOptions), Is.EqualTo(sensed));
        Assert.That(JsonElement.DeepEquals(TextAsJson(result), structured.Value), Is.True);
    }

    /// <summary>With nothing sensed yet, the answer is the reading that says nothing was seen, not an error.</summary>
    [Test]
    public async Task NothingSensed_IsAnsweredAsNothingDetected_NotAnError()
    {
        await using var mcp = await ServedAsync(new PretendPresenceSensor(), new PretendThermalSensor());
        var nothing = new PresenceReading(new RadarReading(false, 0), new HeatReading(false));

        var result = await CallAsync(mcp.Client, GetPresence);

        Assert.That(result.IsError, Is.Not.True);
        Assert.That(result.StructuredContent?.Deserialize<PresenceReading>(McpJsonUtilities.DefaultOptions),
            Is.EqualTo(nothing));
    }

    /// <summary>
    /// The warm regions sensed come back in order, each with its place, size and peak temperature, inside a record,
    /// since structured content is always a JSON object; with none, the list is empty and it isn't an error.
    /// </summary>
    [Test]
    public async Task Hotspots_AreAnsweredInOrder_InARecord_AndNoneIsAnEmptyList()
    {
        var thermal = new PretendThermalSensor();
        await using var mcp = await ServedAsync(new PretendPresenceSensor(), thermal);
        var none = await CallAsync(mcp.Client, GetHotspots);
        Hotspot[] sensed = [new(3, 4, 2, 5, 36.5), new(20, 10, 4, 3, 41.25)];
        thermal.Sense(sensed);

        var two = await CallAsync(mcp.Client, GetHotspots);

        Assert.That(none.IsError, Is.Not.True);
        Assert.That(HotspotsOf(none), Is.Empty);
        Assert.That(two.IsError, Is.Not.True);
        Assert.That(HotspotsOf(two), Is.EqualTo(sensed));
        Assert.That(JsonElement.DeepEquals(TextAsJson(two), two.StructuredContent!.Value), Is.True);
    }

    /// <summary>
    /// A reading no gate let in is refused as the tool's error, which ends with why, and the sensor is never asked.
    /// </summary>
    [TestCase(GetPresence)]
    [TestCase(GetHotspots)]
    public async Task AReadingWithNoTicket_IsRefused_AndTheSensorIsNotAsked(string name)
    {
        var sensor = new HeldSensor();
        await using var mcp = await InMemoryMcp.StartAsync(new SensorTools(sensor, sensor).ServerTools);
        var notAdmitted = new NotAdmittedHoles(name);

        var result = await CallAsync(mcp.Client, name);

        var text = string.Concat(result.Content.OfType<TextContentBlock>().Select(block => block.Text));
        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(text, Does.EndWith(MessageText.Format(GateMessage.NotAdmitted, notAdmitted)));
            Assert.That(sensor.Reading.IsCompleted, Is.False);
        });
    }

    /// <summary>A reading whose call is cancelled passes the cancellation on to the sensor.</summary>
    [TestCase(GetPresence)]
    [TestCase(GetHotspots)]
    public async Task ACancelledReading_ReachesTheSensorsToken(string name)
    {
        var sensor = new HeldSensor();
        await using var mcp = await ServedAsync(sensor, sensor);
        using var cancel = new CancellationTokenSource();
        var reading = CallAsync(mcp.Client, name, cancel.Token);
        await sensor.Reading.WaitAsync(Patience);

        await cancel.CancelAsync();

        Assert.That(async () => await reading, Throws.InstanceOf<OperationCanceledException>());
        await sensor.Cancelled.WaitAsync(Patience);
    }

    /// <summary>
    /// A server with the sensors' tools for these two sensors, every call let in under a ticket, and a client
    /// connected to it.
    /// </summary>
    private static Task<InMemoryMcp> ServedAsync(IPresenceSensor presence, IThermalSensor thermal) =>
        InMemoryMcp.StartAsync(new SensorTools(presence, thermal).ServerTools, [], filters: Admitting.Under(AnyTicket));

    /// <summary>Calls a reading's tool, which takes no input; a call that never answers fails the test.</summary>
    private static async Task<CallToolResult> CallAsync(
        McpClient client, string name, CancellationToken cancellationToken = default) =>
        await client.CallToolAsync(name, cancellationToken: cancellationToken).AsTask().WaitAsync(Patience);

    /// <summary>The hotspots a thermal reading answered, read from its structured content.</summary>
    private static IReadOnlyList<Hotspot> HotspotsOf(CallToolResult result) =>
        result.StructuredContent!.Value.Deserialize<ThermalReading>(McpJsonUtilities.DefaultOptions)!.Hotspots;

    /// <summary>The answer's text, read as JSON.</summary>
    private static JsonElement TextAsJson(CallToolResult result) =>
        JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text).RootElement;
}
