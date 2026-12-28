using System.Text.Json;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Thermal;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.TimedOut;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Presence;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Camera.Pace;
using Nagwag.Devices.Service.Tests.Control.Presence;
using Nagwag.Devices.Service.Tests.Gate.Fakes;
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
        new(1, OperatingState.Watching, DateTimeOffset.UnixEpoch, CancellationToken.None, Look: 1);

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
    /// The presence tool, as the model sees it listed, names the parts its answer has, unseen among them, and its
    /// description tells what an empty half's leftOut, unseen and changedDuringRead say.
    /// </summary>
    [Test]
    public async Task ThePresenceTool_ListsWhyAHalfIsEmpty_InItsSchemaAndItsWords()
    {
        await using var mcp = await ServedAsync(new PretendPresenceSensor(), new PretendThermalSensor());

        var tools = await mcp.Client.ListToolsAsync();
        var presence = tools.Single(listed => listed.Name == GetPresence).ProtocolTool;

        var properties = presence.OutputSchema!.Value.GetProperty("properties").EnumerateObject()
            .Select(part => part.Name);
        Assert.Multiple(() =>
        {
            Assert.That(properties,
                Is.EquivalentTo(new[] { "radar", "heat", "leftOut", "unseen", "changedDuringRead" }));
            Assert.That(presence.Description, Does.Contain("unseen names it"));
            Assert.That(presence.Description, Does.Contain("changedDuringRead names it"));
            Assert.That(presence.Description, Does.Contain("asking again gives a fresh reading"));
            Assert.That(presence.Description, Does.Contain("never evidence that nobody is there"));
        });
    }

    /// <summary>
    /// With both sensors ok, what they sensed comes back as the reply's record, the radar and the heat sensor as two
    /// parts and no verdict of their own, nothing left out, and the same JSON comes as text for a client that reads
    /// only text.
    /// </summary>
    [Test]
    public async Task APresenceReading_IsAnsweredAsItsRecord_TheRadarAndTheHeatApart()
    {
        var presence = new PretendPresenceSensor();
        presence.Sense(new PresenceReading(new RadarReading(true, 7.5), new HeatReading(false)));
        await using var mcp = await ServedAsync(presence, new PretendThermalSensor());

        var result = await CallAsync(mcp.Client, GetPresence);

        var structured = result.StructuredContent;
        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.Not.True);
            Assert.That(structured, Is.Not.Null);
        });
        Assert.That(structured!.Value.EnumerateObject().Select(part => part.Name),
            Is.EqualTo(new[] { "radar", "heat", "leftOut", "unseen", "changedDuringRead" }));
        var reply = ReplyOf(result);
        Assert.Multiple(() =>
        {
            Assert.That(reply.Radar, Is.EqualTo(new RadarReading(true, 7.5)));
            Assert.That(reply.Heat, Is.EqualTo(new HeatReading(false)));
            Assert.That(reply.LeftOut, Is.Empty);
            Assert.That(reply.Unseen, Is.Empty);
            Assert.That(reply.ChangedDuringRead, Is.Empty);
            Assert.That(JsonElement.DeepEquals(TextAsJson(result), structured.Value), Is.True);
        });
    }

    /// <summary>With nothing sensed yet, the answer is the reading that says nothing was seen, not an error.</summary>
    [Test]
    public async Task NothingSensed_IsAnsweredAsNothingDetected_NotAnError()
    {
        await using var mcp = await ServedAsync(new PretendPresenceSensor(), new PretendThermalSensor());

        var result = await CallAsync(mcp.Client, GetPresence);

        var reply = ReplyOf(result);
        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.Not.True);
            Assert.That(reply.Radar, Is.EqualTo(new RadarReading(false, 0)));
            Assert.That(reply.Heat, Is.EqualTo(new HeatReading(false)));
        });
    }

    /// <summary>
    /// With the radar down, its half is left out though the sensor still reads a plausible one: the reply carries no
    /// radar reading, the heat sensor's own, and the radar's health as the register holds it, by its wire names, its
    /// reason's code among them.
    /// </summary>
    [Test]
    public async Task TheRadarDown_IsLeftOut_AndNamed_ThoughItStillReads()
    {
        var (mcp, register) = await PlausibleSensorsAsync();
        await using var _ = mcp;
        register.MarkDown(DevicePart.Radar, PartReason.NoResponse);

        var result = await CallAsync(mcp.Client, GetPresence);

        var reply = ReplyOf(result);
        var leftOutOnTheWire = result.StructuredContent!.Value.GetProperty("leftOut").EnumerateArray()
            .Select(health => (health.GetProperty("part").GetString(), health.GetProperty("condition").GetString(),
                health.GetProperty("reason").GetString()));
        Assert.Multiple(() =>
        {
            Assert.That(reply.Radar, Is.Null);
            Assert.That(reply.Heat, Is.EqualTo(new HeatReading(true)));
            Assert.That(reply.LeftOut,
                Is.EqualTo(
                    new[] { new PartHealth(DevicePart.Radar, PartCondition.Unavailable, PartReason.NoResponse) }));
            Assert.That(leftOutOnTheWire, Is.EqualTo(new[] { ("radar", "unavailable", "no_response") }));
        });
    }

    /// <summary>With the heat sensor down, its half is left out the same way, and the radar's is kept.</summary>
    [Test]
    public async Task TheHeatSensorDown_IsLeftOut_AndNamed_ThoughItStillReads()
    {
        var (mcp, register) = await PlausibleSensorsAsync();
        await using var _ = mcp;
        register.MarkDown(DevicePart.HeatSensor, PartReason.BadReadings);

        var result = await CallAsync(mcp.Client, GetPresence);

        var reply = ReplyOf(result);
        Assert.Multiple(() =>
        {
            Assert.That(reply.Radar, Is.EqualTo(new RadarReading(true, 2)));
            Assert.That(reply.Heat, Is.Null);
            Assert.That(reply.LeftOut,
                Is.EqualTo(new[]
                {
                    new PartHealth(DevicePart.HeatSensor, PartCondition.Unavailable, PartReason.BadReadings)
                }));
        });
    }

    /// <summary>
    /// With both down, a call that reaches the tool anyway carries no reading at all, and names both, in order. The
    /// gate refuses such a call before it gets here.
    /// </summary>
    [Test]
    public async Task BothSensorsDown_AreBothLeftOut()
    {
        var (mcp, register) = await PlausibleSensorsAsync();
        await using var _ = mcp;
        register.MarkDown(DevicePart.Radar, PartReason.NoResponse);
        register.MarkDown(DevicePart.HeatSensor, PartReason.BadReadings);

        var result = await CallAsync(mcp.Client, GetPresence);

        var reply = ReplyOf(result);
        Assert.Multiple(() =>
        {
            Assert.That(reply.Radar, Is.Null);
            Assert.That(reply.Heat, Is.Null);
            Assert.That(reply.LeftOut.Select(health => health.Part),
                Is.EqualTo(new[] { DevicePart.Radar, DevicePart.HeatSensor }));
        });
    }

    /// <summary>
    /// With the radar ok but unseen by its health check, its half is no evidence: the reply carries no radar reading,
    /// leaves nothing out, since its health is ok, and names it unseen by the health check, by its wire names, while
    /// the heat sensor's half is kept.
    /// </summary>
    [Test]
    public async Task TheRadarUnseen_IsNoEvidence_AndNamedUnseen_ThoughItsHealthIsOk()
    {
        var (mcp, register) = await PlausibleSensorsAsync();
        await using var _ = mcp;
        register.MarkMonitoringFailed(MonitoringKind.HealthCheck, [DevicePart.Radar]);

        var result = await CallAsync(mcp.Client, GetPresence);

        var reply = ReplyOf(result);
        var unseen = result.StructuredContent!.Value.GetProperty("unseen").EnumerateArray().Single();
        Assert.Multiple(() =>
        {
            Assert.That(reply.Radar, Is.Null);
            Assert.That(reply.Heat, Is.EqualTo(new HeatReading(true)));
            Assert.That(reply.LeftOut, Is.Empty);
            Assert.That(unseen.GetProperty("monitor").GetString(), Is.EqualTo("health_check_failed"));
            Assert.That(unseen.GetProperty("parts").EnumerateArray().Select(part => part.GetString()),
                Is.EqualTo(new[] { "radar" }));
        });
    }

    /// <summary>
    /// A sensor down and unseen at once is named in both: its health, and that its check can't see it.
    /// </summary>
    [Test]
    public async Task ASensorDownAndUnseen_IsNamedInBoth()
    {
        var (mcp, register) = await PlausibleSensorsAsync();
        await using var _ = mcp;
        register.MarkDown(DevicePart.HeatSensor, PartReason.BadReadings);
        register.MarkMonitoringFailed(MonitoringKind.HealthCheck, [DevicePart.HeatSensor]);

        var result = await CallAsync(mcp.Client, GetPresence);

        var reply = ReplyOf(result);
        Assert.Multiple(() =>
        {
            Assert.That(reply.Radar, Is.EqualTo(new RadarReading(true, 2)));
            Assert.That(reply.Heat, Is.Null);
            Assert.That(reply.LeftOut.Select(health => health.Part), Is.EqualTo(new[] { DevicePart.HeatSensor }));
            Assert.That(UnseenIn(reply), Is.EqualTo(new[] { (MonitoringKind.HealthCheck, DevicePart.HeatSensor) }));
        });
    }

    /// <summary>Once the health check sees both sensors again, both halves count again and nothing is unseen.</summary>
    [Test]
    public async Task SensorsSeenAgain_CountAgain()
    {
        var (mcp, register) = await PlausibleSensorsAsync();
        await using var _ = mcp;
        DevicePart[] both = [DevicePart.Radar, DevicePart.HeatSensor];
        register.MarkMonitoringFailed(MonitoringKind.HealthCheck, both);
        var whileUnseen = ReplyOf(await CallAsync(mcp.Client, GetPresence));

        register.ClearMonitoringFailed(MonitoringKind.HealthCheck, both);
        var seenAgain = ReplyOf(await CallAsync(mcp.Client, GetPresence));

        Assert.Multiple(() =>
        {
            Assert.That((whileUnseen.Radar, whileUnseen.Heat), Is.EqualTo(((RadarReading?)null, (HeatReading?)null)));
            Assert.That(UnseenIn(whileUnseen).Select(unseen => unseen.Part), Is.EqualTo(both));
            Assert.That(seenAgain.Radar, Is.EqualTo(new RadarReading(true, 2)));
            Assert.That(seenAgain.Heat, Is.EqualTo(new HeatReading(true)));
            Assert.That(seenAgain.Unseen, Is.Empty);
        });
    }

    /// <summary>
    /// Only the health check's sight of the two presence sensors counts: presence sampling failing, and the thermal
    /// sensor unseen by its check, leave both halves kept and nothing unseen in the reply.
    /// </summary>
    [Test]
    public async Task OtherWaysOfWatchingAndOtherParts_AreNotUnseenHere()
    {
        var (mcp, register) = await PlausibleSensorsAsync();
        await using var _ = mcp;
        register.MarkMonitoringFailed(MonitoringKind.PresenceSampling, [DevicePart.Radar, DevicePart.HeatSensor]);
        register.MarkMonitoringFailed(MonitoringKind.HealthCheck, [DevicePart.ThermalSensor]);

        var reply = ReplyOf(await CallAsync(mcp.Client, GetPresence));

        Assert.Multiple(() =>
        {
            Assert.That(reply.Radar, Is.EqualTo(new RadarReading(true, 2)));
            Assert.That(reply.Heat, Is.EqualTo(new HeatReading(true)));
            Assert.That(reply.Unseen, Is.Empty);
        });
    }

    /// <summary>
    /// A radar whose trust changed while it was read, unseen then seen again, gives no reading though it is ok and
    /// seen now: it is named in changedDuringRead, by its wire name, and in neither leftOut nor unseen.
    /// </summary>
    [Test]
    public async Task ASensorWhoseTrustChangedDuringTheRead_IsNamedChanged_AndGivesNoReading()
    {
        var presence = new FailingPresence();
        presence.Sense(new PresenceReading(new RadarReading(true, 2), new HeatReading(true)));
        var thermal = new PretendThermalSensor();
        var register = await CheckedRegisterAsync(presence, thermal);
        presence.DuringRead(() =>
        {
            register.MarkMonitoringFailed(MonitoringKind.HealthCheck, [DevicePart.Radar]);
            register.ClearMonitoringFailed(MonitoringKind.HealthCheck, [DevicePart.Radar]);
        });
        await using var mcp = await ServedAsync(presence, thermal, register);

        var result = await CallAsync(mcp.Client, GetPresence);

        var reply = ReplyOf(result);
        var changed = result.StructuredContent!.Value.GetProperty("changedDuringRead").EnumerateArray()
            .Select(part => part.GetString());
        Assert.Multiple(() =>
        {
            Assert.That(reply.Radar, Is.Null);
            Assert.That(reply.Heat, Is.EqualTo(new HeatReading(true)));
            Assert.That(reply.LeftOut, Is.Empty);
            Assert.That(reply.Unseen, Is.Empty);
            Assert.That(changed, Is.EqualTo(new[] { "radar" }));
        });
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

        Assert.Multiple(() =>
        {
            Assert.That(none.IsError, Is.Not.True);
            Assert.That(HotspotsOf(none), Is.Empty);
            Assert.That(two.IsError, Is.Not.True);
            Assert.That(HotspotsOf(two), Is.EqualTo(sensed));
            Assert.That(JsonElement.DeepEquals(TextAsJson(two), two.StructuredContent!.Value), Is.True);
        });
    }

    /// <summary>
    /// A reading that reaches its tool with no ticket from the gate is the device's own defect: the caller reads the
    /// gate's one fixed failure, the gate logs why, and the sensor is never asked.
    /// </summary>
    [TestCase(DeviceTool.MotionGetPresence)]
    [TestCase(DeviceTool.ThermalGetHotspots)]
    public async Task AReadingWithNoTicket_IsTheDevicesDefect_AndTheSensorIsNotAsked(DeviceTool tool)
    {
        var sensor = new HeldSensor();
        var register = await CheckedRegisterAsync(sensor, sensor);
        using var gate = new TicketLosingGate();
        await using var mcp =
            await InMemoryMcp.StartAsync(ToolsOver(sensor, sensor, register).ServerTools, [], filters: gate.Filters);

        var result = await CallAsync(mcp.Client, tool.Wire());

        Assert.Multiple(() =>
        {
            gate.AssertFailedWithNoTicket(tool, result);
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
    /// A reading under way when the camera leaves the state it was let in under is stopped at the sensor, though its
    /// caller never cancelled: the state's end reaches the sensor's token, and the call answers an error, never a
    /// reading.
    /// </summary>
    [TestCase(GetPresence)]
    [TestCase(GetHotspots)]
    public async Task AReadingUnderWay_IsStoppedAtTheSensor_WhenItsStateEnds(string name)
    {
        var sensor = new HeldSensor();
        using var states = new CameraStates(new FakeTimeProvider());
        var tools = ToolsOver(sensor, sensor, await CheckedRegisterAsync(sensor, sensor));
        await using var mcp = await InMemoryMcp.StartAsync(tools.ServerTools, [], filters: Admitting.Now(states));
        var reading = CallAsync(mcp.Client, name);
        await sensor.Reading.WaitAsync(Patience);

        states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);
        var stopped = await Task.WhenAny(sensor.Cancelled, Task.Delay(Patience)) == sensor.Cancelled;
        var result = await reading;

        Assert.Multiple(() =>
        {
            Assert.That(stopped, Is.True, "The state ended, and the sensor's reading went on.");
            Assert.That(result.IsError, Is.True);
        });
    }

    /// <summary>
    /// A sensor that ignores the state's end and answers after it is never answered: the reading belongs to a state
    /// the camera has left, so behind the real gate the caller is asked again, with no reading.
    /// </summary>
    [TestCase(GetPresence)]
    [TestCase(GetHotspots)]
    public async Task AReadingAnsweredAfterItsStateEnded_IsNeverAnswered(string name)
    {
        var sensor = new HeldSensor(deaf: true);
        using var states = new CameraStates(new FakeTimeProvider());
        var register = await CheckedRegisterAsync(sensor, sensor);
        var tools = ToolsOver(sensor, sensor, register);
        HashSet<DeviceAction> alwaysAllowed = [DeviceAction.MotionGetPresence, DeviceAction.ThermalGetHotspots];
        var leaseBound = Enum.GetValues<DeviceAction>().ToHashSet();
        var readings = new CallPermissions(alwaysAllowed, leaseBound);
        var gate = new ToolGate(states, readings, register, NullLogger<ToolGate>.Instance);
        await using var mcp = await InMemoryMcp.StartAsync(tools.ServerTools, [],
            filters: filters => filters.CallToolFilters.Add(gate.Guard));
        var reading = CallAsync(mcp.Client, name);
        await sensor.Reading.WaitAsync(Patience);

        states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);
        sensor.Release();
        var result = await reading;

        var askAgain = MessageText.Template(GateToolMessage.StateChangedDuringCall);
        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(result.Content.OfType<TextContentBlock>().Single().Text, Is.EqualTo(askAgain));
            Assert.That(result.StructuredContent, Is.Null);
        });
    }

    /// <summary>
    /// A server with the sensors' tools for these two sensors, their register checked once, every call let in under
    /// a ticket, and a client connected to it.
    /// </summary>
    private static async Task<InMemoryMcp> ServedAsync(IPresenceSensor presence, IThermalSensor thermal) =>
        await ServedAsync(presence, thermal, await CheckedRegisterAsync(presence, thermal));

    /// <summary>The same, with this register, which the test marks parts down on.</summary>
    private static Task<InMemoryMcp> ServedAsync(
        IPresenceSensor presence, IThermalSensor thermal, HealthRegister register) =>
        InMemoryMcp.StartAsync(ToolsOver(presence, thermal, register).ServerTools, [],
            filters: Admitting.Under(AnyTicket));

    /// <summary>
    /// The sensors' tools over this register: presence kept as it holds each half, and a failed sensor marked down in
    /// it, on a clock that never reaches the read's deadline.
    /// </summary>
    private static SensorTools ToolsOver(IPresenceSensor presence, IThermalSensor thermal, HealthRegister register) =>
        new(presence, thermal, new PresenceEvidence(register),
            new PartCalls(register, new OverdueCalls(new FakeTimeProvider(), NullLogger<OverdueCalls>.Instance),
                camera: null),
            OpenPace.CreateSigns(), Options.Create(new PresenceOptions()));

    /// <summary>
    /// The pretend sensors, both sensing someone at two metres, so a half left out would have read plausibly, served
    /// with the register a test marks down.
    /// </summary>
    private static async Task<(InMemoryMcp Mcp, HealthRegister Register)> PlausibleSensorsAsync()
    {
        var presence = new PretendPresenceSensor();
        presence.Sense(new PresenceReading(new RadarReading(true, 2), new HeatReading(true)));
        var thermal = new PretendThermalSensor();
        var register = await CheckedRegisterAsync(presence, thermal);
        return (await ServedAsync(presence, thermal, register), register);
    }

    /// <summary>A register of a device given these two sensors, after their first check.</summary>
    private static async Task<HealthRegister> CheckedRegisterAsync(IPresenceSensor presence, IThermalSensor thermal)
    {
        // A held sensor plays both and answers for all three parts at once, so it is given as the one driver it is: the
        // register takes a driver's answer only when it is for exactly the parts it was given.
        HealthRegister.Source[] sensors = ReferenceEquals(presence, thermal)
            ? [new(presence, [DevicePart.Radar, DevicePart.HeatSensor, DevicePart.ThermalSensor])]
            : [new(presence, IPresenceSensor.Parts), new(thermal, [DevicePart.ThermalSensor])];
        var register = new HealthRegister(DeviceProfile.Camera, sensors, NullLogger<HealthRegister>.Instance);
        await register.RefreshAsync(CancellationToken.None);
        return register;
    }

    /// <summary>Each part the reply names unseen, with the way of watching that can't see it.</summary>
    private static IEnumerable<(MonitoringKind Monitor, DevicePart Part)> UnseenIn(PresenceReply reply) =>
        reply.Unseen.SelectMany(fault => fault.Parts.Select(part => (fault.Monitor, part)));

    /// <summary>The presence reply, read from the answer's structured content.</summary>
    private static PresenceReply ReplyOf(CallToolResult result) =>
        result.StructuredContent!.Value.Deserialize<PresenceReply>(McpJsonUtilities.DefaultOptions)!;

    /// <summary>Calls a reading's tool, which takes no input; a call that never answers fails the test.</summary>
    private static async Task<CallToolResult> CallAsync(
        McpClient client, string name, CancellationToken cancellationToken = default) =>
        await client.CallToolAsync(name, cancellationToken: cancellationToken).AsTask().WaitAsync(Patience);

    /// <summary>The hotspots a thermal reading answered, read from its structured content.</summary>
    private static IReadOnlyList<Hotspot> HotspotsOf(CallToolResult result) =>
        result.StructuredContent!.Value.Deserialize<ThermalReading>(McpJsonUtilities.DefaultOptions)!.Hotspots;

    /// <summary>The answer's text, read as JSON.</summary>
    private static JsonElement TextAsJson(CallToolResult result) =>
        JsonElement.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
}
