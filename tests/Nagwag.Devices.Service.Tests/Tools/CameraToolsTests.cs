using System.Reflection;
using System.Text.Json;
using LouisAgent.Abstractions.Messages;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.Messages.Camera.Holes;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.Gate.Holes;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Health.Fakes;
using Nagwag.Devices.Service.Tests.Tools.Fakes;
using Nagwag.Devices.Service.Tools;

namespace Nagwag.Devices.Service.Tests.Tools;

/// <summary>
/// The camera's pan tool, listed and called through a real MCP client, on the pretend camera with the eye's range of
/// -35 to 35 degrees. A pan inside the range turns the camera; one past it is refused, and the camera stays put.
/// </summary>
public class CameraToolsTests
{
    private const string SetPan = "camera_set_pan";

    private static readonly AimReach EyeRanges = new(new AngleRange(-35, 35), new AngleRange(-35, 35));

    /// <summary>How long a test waits for what the server does on its own, such as a cancellation arriving.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private FrameStore _store = null!;
    private CameraStates _states = null!;

    /// <summary>
    /// A store for the pictures the camera's tools keep, though a pan keeps none, and the camera's state.
    /// </summary>
    [SetUp]
    public void SetUp()
    {
        _store = new FrameStore(FrameLimits.Default, TimeProvider.System);
        _states = new CameraStates(TimeProvider.System);
    }

    /// <summary>The store's timer and the state's lease go with them.</summary>
    [TearDown]
    public void TearDown()
    {
        _store.Dispose();
        _states.Dispose();
    }

    /// <summary>The tool is listed under its wire name and title, with the four hints a client reads.</summary>
    [Test]
    public async Task TheList_NamesSetPan_WithItsTitleAndHints()
    {
        await using var mcp = await ServedAsync(new PretendCamera());

        var tool = await ListedSetPanAsync(mcp.Client);

        var hints = tool.ProtocolTool.Annotations;
        Assert.Multiple(() =>
        {
            Assert.That(tool.ProtocolTool.Title, Is.EqualTo("camera.set_pan"));
            Assert.That(hints?.ReadOnlyHint, Is.False);
            Assert.That(hints?.DestructiveHint, Is.False);
            Assert.That(hints?.IdempotentHint, Is.True);
            Assert.That(hints?.OpenWorldHint, Is.True);
        });
    }

    /// <summary>What the method and its parameter say about themselves is what a caller reads in the listing.</summary>
    [Test]
    public async Task TheDescriptions_ReachTheListingAndTheInputSchema()
    {
        await using var mcp = await ServedAsync(new PretendCamera());
        var method = typeof(CameraTools).GetMethod(nameof(CameraTools.SetPanAsync))!;
        var degrees = method.GetParameters()[0];

        var tool = await ListedSetPanAsync(mcp.Client);

        var degreesInSchema = tool.ProtocolTool.InputSchema.GetProperty("properties").GetProperty(degrees.Name!);
        Assert.Multiple(() =>
        {
            Assert.That(tool.Description, Is.EqualTo(DescriptionOf(method)).And.Not.Empty);
            Assert.That(degreesInSchema.GetProperty("description").GetString(),
                Is.EqualTo(DescriptionOf(degrees)).And.Not.Empty);
        });
    }

    /// <summary>A pan inside the range turns the camera and answers the angle it now faces.</summary>
    [Test]
    public async Task APanInsideTheRange_TurnsTheCamera_AndAnswersItsAngle()
    {
        var camera = new PretendCamera();
        await using var mcp = await ServedAsync(camera);

        var result = await PanAsync(mcp.Client, 30);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.Not.True);
            Assert.That(TextOf(result), Is.EqualTo("30"));
            Assert.That(camera.Aim, Is.EqualTo(new AimAngles(30, 0)));
        });
    }

    /// <summary>A pan moves the pan alone: the tilt the head already has is kept as it was.</summary>
    [Test]
    public async Task APan_KeepsTheTilt()
    {
        var camera = new PretendCamera();
        await camera.AimAtAsync(new AimAngles(10, -5), CancellationToken.None);
        await using var mcp = await ServedAsync(camera);

        var result = await PanAsync(mcp.Client, 20);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.Not.True);
            Assert.That(camera.Aim, Is.EqualTo(new AimAngles(20, -5)));
        });
    }

    /// <summary>A pan past the range is an error that names the range, and the camera is never asked to turn.</summary>
    [Test]
    public async Task APanPastTheRange_IsRefused_AndTheCameraStaysPut()
    {
        var camera = new PretendCamera();
        await camera.AimAtAsync(new AimAngles(10, 0), CancellationToken.None);
        await using var mcp = await ServedAsync(camera);
        var refusal = new PanPastLimitHoles(400, -35, 35);

        var result = await PanAsync(mcp.Client, 400);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(MessageText.Format(CameraToolMessage.PanPastLimit, refusal)));
            Assert.That(TextOf(result), Does.Contain("400").And.Contain("-35"));
            Assert.That(camera.Aim, Is.EqualTo(new AimAngles(10, 0)));
        });
    }

    /// <summary>A pan no gate let in is refused, saying so, and the camera is never asked to turn.</summary>
    [Test]
    public async Task APanWithNoTicket_IsRefused_AndTheCameraStaysPut()
    {
        var camera = new PretendCamera();
        await using var mcp = await InMemoryMcp.StartAsync(ToolsFor(camera));
        var notAdmitted = new NotAdmittedHoles(SetPan);

        var result = await PanAsync(mcp.Client, 20);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(MessageText.Format(GateMessage.NotAdmitted, notAdmitted)));
            Assert.That(camera.Aim, Is.EqualTo(AimAngles.Home));
        });
    }

    /// <summary>
    /// A pan let in under a state the camera has since left is refused as stale, and the camera is never asked.
    /// </summary>
    [Test]
    public async Task APanFromAStateLeft_IsRefused_AndTheCameraStaysPut()
    {
        var camera = new PretendCamera();
        var inBoot = _states.Ticket;
        _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);
        await using var mcp = await InMemoryMcp.StartAsync(ToolsFor(camera), [], filters: Admitting.Under(inBoot));

        var result = await PanAsync(mcp.Client, 20);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(MessageText.Template(CameraToolMessage.StateChanged)));
            Assert.That(camera.Aim, Is.EqualTo(AimAngles.Home));
        });
    }

    /// <summary>
    /// An angle that isn't a whole number, too big for one, or a word is refused, and the camera is never asked. The
    /// SDK can't read it as the tool's whole-number angle, and answers that as the tool's error, not a JSON-RPC one.
    /// </summary>
    [TestCase("1.5")]
    [TestCase("1e400")]
    [TestCase("\"NaN\"")]
    public async Task AnAngleThatIsntAWholeNumber_IsRefused_AndTheCameraIsNeverAsked(string degrees)
    {
        var camera = new HeldCamera(stopsAt: new AimAngles(0, 0));
        camera.LetGo();
        await using var mcp = await ServedAsync(camera);
        var arguments = new Dictionary<string, object?> { ["degrees"] = JsonElement.Parse(degrees) };

        var result = await mcp.Client.CallToolAsync(SetPan, arguments).AsTask().WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo($"An error occurred invoking '{SetPan}'."));
            Assert.That(camera.Asked, Is.Zero);
        });
    }

    /// <summary>While a pan is under way, the next is refused, naming the turn, and never reaches the camera.</summary>
    [Test]
    public async Task APanWhileTurning_IsRefused_NamingTheTurn()
    {
        var camera = new HeldCamera(stopsAt: new AimAngles(12, 0));
        await using var mcp = await ServedAsync(camera);
        var first = PanAsync(mcp.Client, 30);
        await camera.Turning.WaitAsync(Patience);
        var turning = new CameraTurningHoles("pan", 30);
        var readsBefore = camera.AimReads;

        var second = await PanAsync(mcp.Client, -30);

        Assert.Multiple(() =>
        {
            Assert.That(second.IsError, Is.True);
            Assert.That(TextOf(second),
                Is.EqualTo(MessageText.Format(CameraToolMessage.CameraTurning, turning)));
            Assert.That(camera.Asked, Is.EqualTo(1));
            Assert.That(camera.AimReads, Is.EqualTo(readsBefore), "the refused pan read the head");
        });
        camera.LetGo();
        Assert.That(TextOf(await first), Is.EqualTo("30"));
    }

    /// <summary>
    /// A pan let in under a state the camera has since left is refused before the head is read: the tilt it would
    /// keep is read only once the camera is held.
    /// </summary>
    [Test]
    public async Task APanFromAStateLeft_NeverReadsTheHead()
    {
        var camera = new HeldCamera(stopsAt: AimAngles.Home);
        var inBoot = _states.Ticket;
        _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);
        await using var mcp = await InMemoryMcp.StartAsync(ToolsFor(camera), [], filters: Admitting.Under(inBoot));

        var result = await PanAsync(mcp.Client, 20);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(camera.AimReads, Is.Zero);
            Assert.That(camera.Asked, Is.Zero);
        });
    }

    /// <summary>
    /// Once the controller has left the head at pan 20 and tilt 10, a caller's pan to 5 reaches the camera as one aim
    /// of pan 5 and tilt 10, the head read once, after the camera was taken.
    /// </summary>
    [Test]
    public async Task APan_ReachesTheCameraAsOneAim_KeepingTheTiltItRead()
    {
        var camera = new HeldCamera(stopsAt: AimAngles.Home);
        var work = new CameraWork(_states);
        using (await work.TakeWhenFreeAsync(CameraJob.AimAt(new AimAngles(20, 10)), _states.Ticket,
                   CancellationToken.None))
        {
            camera.Place(new AimAngles(20, 10));
            work.Free();
        }

        var tools = new CameraTools(EyeRanges, camera, _store, new FrameAddress("camera"), work,
            LonePartCalls.Create());
        await using var mcp = await InMemoryMcp.StartAsync(tools.ServerTools, [], filters: Admitting.Now(_states));
        var pan = PanAsync(mcp.Client, 5);
        await camera.Turning.WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(camera.AimAsked, Is.EqualTo(new AimAngles(5, 10)));
            Assert.That(camera.AimReads, Is.EqualTo(1));
        });
        camera.LetGo();
        await pan;
    }

    /// <summary>
    /// The tilt a pan keeps is kept exactly when it sits inside the tilt's range, and is brought to the range's
    /// nearest end when the head was left outside it, in the same one aim.
    /// </summary>
    [TestCase(8, 8)]
    [TestCase(-10, -10)]
    [TestCase(30, 10)]
    [TestCase(-30, -10)]
    public async Task APan_KeepsATiltInsideItsRange_AndBringsOneOutsideToItsNearestEnd(int tilt, int reached)
    {
        var camera = new HeldCamera(stopsAt: AimAngles.Home);
        camera.Place(new AimAngles(0, tilt));
        camera.LetGo();
        var narrowTilt = EyeRanges with { Tilt = new AngleRange(-10, 10) };
        await using var mcp = await ServedAsync(camera, narrowTilt);

        var result = await PanAsync(mcp.Client, 5);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.Not.True);
            Assert.That(camera.AimAsked, Is.EqualTo(new AimAngles(5, reached)));
        });
    }

    /// <summary>A pan past the range while the camera is turning is refused for the range, not for the turn.</summary>
    [Test]
    public async Task APanPastTheRangeWhileTurning_IsRefusedForTheRange()
    {
        var camera = new HeldCamera(stopsAt: new AimAngles(12, 0));
        await using var mcp = await ServedAsync(camera);
        var first = PanAsync(mcp.Client, 30);
        await camera.Turning.WaitAsync(Patience);
        var pastLimit = new PanPastLimitHoles(400, -35, 35);

        var second = await PanAsync(mcp.Client, 400);

        Assert.Multiple(() =>
        {
            Assert.That(second.IsError, Is.True);
            Assert.That(TextOf(second),
                Is.EqualTo(MessageText.Format(CameraToolMessage.PanPastLimit, pastLimit)));
        });
        camera.LetGo();
        await first;
    }

    /// <summary>Cancelling a pan on the client reaches the camera, which stops at the angle it reached.</summary>
    [Test]
    public async Task ACancelledPan_StopsTheCamera_WhereItReached()
    {
        var camera = new HeldCamera(stopsAt: new AimAngles(12, 0));
        await using var mcp = await ServedAsync(camera);

        var cancelled = await CancelAPanAsync(mcp.Client, camera);

        Assert.Multiple(() =>
        {
            Assert.That(cancelled, Is.InstanceOf<OperationCanceledException>());
            Assert.That(camera.Aim, Is.EqualTo(new AimAngles(12, 0)));
        });
    }

    /// <summary>Once a pan was cancelled, the camera is free, and takes the next pan.</summary>
    [Test]
    public async Task AfterACancelledPan_TheCameraTakesTheNext()
    {
        var camera = new HeldCamera(stopsAt: new AimAngles(12, 0));
        await using var mcp = await ServedAsync(camera);
        await CancelAPanAsync(mcp.Client, camera);
        camera.LetGo();

        var next = await PanAsync(mcp.Client, 20);

        Assert.Multiple(() =>
        {
            Assert.That(next.IsError, Is.Not.True);
            Assert.That(TextOf(next), Is.EqualTo("20"));
            Assert.That(camera.Aim, Is.EqualTo(new AimAngles(20, 0)));
        });
    }

    /// <summary>
    /// Starts a pan to 30, cancels it on the client once the camera is turning, and waits until the camera has seen
    /// the cancellation. Gives back what the client's call threw.
    /// </summary>
    private static async Task<Exception?> CancelAPanAsync(McpClient client, HeldCamera camera)
    {
        using var cancel = new CancellationTokenSource();
        var pan = PanAsync(client, 30, cancel.Token);
        await camera.Turning.WaitAsync(Patience);

        await cancel.CancelAsync();
        var thrown = await CaughtAsync(pan);

        // The cancellation reaches the server as a message of its own, so the camera hears it a moment later.
        await camera.Cancelled.WaitAsync(Patience);
        return thrown;
    }

    /// <summary>What a call threw, or nothing when it answered.</summary>
    private static async Task<Exception?> CaughtAsync(Task call)
    {
        try
        {
            await call;
            return null;
        }
        catch (Exception thrown)
        {
            return thrown;
        }
    }

    /// <summary>Finds the pan tool in the server's list.</summary>
    private static async Task<McpClientTool> ListedSetPanAsync(McpClient client)
    {
        var tools = await client.ListToolsAsync();
        var setPan = tools.SingleOrDefault(tool => tool.Name == SetPan);
        Assert.That(setPan, Is.Not.Null, $"{SetPan} isn't listed");
        return setPan!;
    }

    /// <summary>
    /// Calls the pan tool with an angle, as the brain will. A call that never answers fails the test instead of
    /// hanging it.
    /// </summary>
    private static async Task<CallToolResult> PanAsync(
        McpClient client, int degrees, CancellationToken cancellationToken = default)
    {
        var arguments = new Dictionary<string, object?> { ["degrees"] = degrees };
        return await client.CallToolAsync(SetPan, arguments, cancellationToken: cancellationToken)
            .AsTask()
            .WaitAsync(Patience);
    }

    /// <summary>
    /// The camera's tools for this camera, within these ranges or the eye's, keeping pictures in the test's store.
    /// </summary>
    private IEnumerable<McpServerTool> ToolsFor(ICamera camera, AimReach? ranges = null) =>
        new CameraTools(ranges ?? EyeRanges, camera, _store, new FrameAddress("camera"), new CameraWork(_states),
            LonePartCalls.Create()).ServerTools;

    /// <summary>
    /// The camera's tools for this camera, within these ranges or the eye's, each call let in under the camera's
    /// state now.
    /// </summary>
    private Task<InMemoryMcp> ServedAsync(ICamera camera, AimReach? ranges = null) =>
        InMemoryMcp.StartAsync(ToolsFor(camera, ranges), [], filters: Admitting.Now(_states));

    /// <summary>The words of a result, all in one.</summary>
    private static string TextOf(CallToolResult result) =>
        string.Concat(result.Content.OfType<TextContentBlock>().Select(block => block.Text));

    /// <summary>What a method or a parameter says about itself, in .NET's description attribute, not NUnit's.</summary>
    private static string? DescriptionOf(ICustomAttributeProvider member) =>
        member.GetCustomAttributes(false).OfType<System.ComponentModel.DescriptionAttribute>().SingleOrDefault()
            ?.Description;
}
