using System.Reflection;
using System.Text.Json;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.Messages.Camera.Holes;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Gate.Fakes;
using Nagwag.Devices.Service.Tests.Health.Fakes;
using Nagwag.Devices.Service.Tests.Tools.Fakes;
using Nagwag.Devices.Service.Tools;

namespace Nagwag.Devices.Service.Tests.Tools;

/// <summary>
/// The camera's two moves, the pan and the tilt, listed and called through a real MCP client, on the pretend camera
/// with the eye's ranges of -35 to 35 degrees; the same tests run for each. A move inside its range moves the head and
/// keeps the other axis; one past it is refused, and the head stays put.
/// </summary>
[TestFixture(AimAxis.Pan)]
[TestFixture(AimAxis.Tilt)]
public class CameraToolsTests(AimAxis axis)
{
    private static readonly AimReach EyeRanges = new(new AngleRange(-35, 35), new AngleRange(-35, 35));

    /// <summary>The camera's settings at their defaults, for the tools' deadlines.</summary>
    private static readonly CameraOptions DefaultSettings = new();

    /// <summary>How long a test waits for what the server does on its own, such as a cancellation arriving.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private FrameStore _store = null!;
    private CameraStates _states = null!;

    /// <summary>The tool that moves this fixture's axis.</summary>
    private DeviceTool Tool => axis == AimAxis.Pan ? DeviceTool.CameraSetPan : DeviceTool.CameraSetTilt;

    /// <summary>The axis the move keeps.</summary>
    private AimAxis Other => axis == AimAxis.Pan ? AimAxis.Tilt : AimAxis.Pan;

    /// <summary>
    /// A store for the pictures the camera's tools keep, though a move keeps none, and the camera's state.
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
    public async Task TheList_NamesTheTool_WithItsTitleAndHints()
    {
        await using var mcp = await ServedAsync(new PretendCamera());

        var tool = await ListedAsync(mcp.Client);

        var hints = tool.ProtocolTool.Annotations;
        Assert.Multiple(() =>
        {
            Assert.That(tool.ProtocolTool.Title, Is.EqualTo($"camera.set_{axis.Wire()}"));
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
        var name = axis == AimAxis.Pan ? nameof(CameraTools.SetPanAsync) : nameof(CameraTools.SetTiltAsync);
        var method = typeof(CameraTools).GetMethod(name)!;
        var degrees = method.GetParameters()[0];

        var tool = await ListedAsync(mcp.Client);

        var degreesInSchema = tool.ProtocolTool.InputSchema.GetProperty("properties").GetProperty(degrees.Name!);
        Assert.Multiple(() =>
        {
            Assert.That(tool.Description, Is.EqualTo(DescriptionOf(method)).And.Not.Empty);
            Assert.That(degreesInSchema.GetProperty("description").GetString(),
                Is.EqualTo(DescriptionOf(degrees)).And.Not.Empty);
        });
    }

    /// <summary>A move inside the range moves the head and answers both angles it now faces.</summary>
    [Test]
    public async Task AMoveInsideTheRange_MovesTheHead_AndAnswersBothAngles()
    {
        var camera = new PretendCamera();
        await using var mcp = await ServedAsync(camera);

        var result = await MoveAsync(mcp.Client, 30);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.Not.True);
            Assert.That(TextOf(result), Is.EqualTo(Answered(Facing(30))));
            Assert.That(camera.Aim, Is.EqualTo(Facing(30)));
        });
    }

    /// <summary>A move moves its own axis alone: the other angle the head already has is kept as it was.</summary>
    [Test]
    public async Task AMove_KeepsTheOtherAxis()
    {
        var camera = new PretendCamera();
        await camera.AimAtAsync(Facing(10, other: -5), CancellationToken.None);
        await using var mcp = await ServedAsync(camera);

        var result = await MoveAsync(mcp.Client, 20);

        Assert.Multiple(() =>
        {
            Assert.That(TextOf(result), Is.EqualTo(Answered(Facing(20, other: -5))));
            Assert.That(camera.Aim, Is.EqualTo(Facing(20, other: -5)));
        });
    }

    /// <summary>
    /// A move past the range is an error that names the axis and its range, and the camera is never asked to move.
    /// </summary>
    [Test]
    public async Task AMovePastTheRange_IsRefused_AndTheHeadStaysPut()
    {
        var camera = new PretendCamera();
        await camera.AimAtAsync(Facing(10), CancellationToken.None);
        await using var mcp = await ServedAsync(camera);
        var refusal = new AimPastLimitHoles(axis.Wire(), 400, -35, 35);

        var result = await MoveAsync(mcp.Client, 400);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(MessageText.Format(CameraToolMessage.AimPastLimit, refusal)));
            Assert.That(TextOf(result), Does.Contain(axis.Wire()).And.Contain("400").And.Contain("-35"));
            Assert.That(camera.Aim, Is.EqualTo(Facing(10)));
        });
    }

    /// <summary>
    /// A move that reaches its tool with no ticket from the gate is the device's own defect: the caller reads the
    /// gate's one fixed failure, the gate logs why, and the camera is never asked to move.
    /// </summary>
    [Test]
    public async Task AMoveWithNoTicket_IsTheDevicesDefect_AndTheHeadStaysPut()
    {
        var camera = new PretendCamera();
        using var gate = new TicketLosingGate();
        await using var mcp = await InMemoryMcp.StartAsync(ToolsFor(camera), [], filters: gate.Filters);

        var result = await MoveAsync(mcp.Client, 20);

        Assert.Multiple(() =>
        {
            gate.AssertFailedWithNoTicket(Tool, result);
            Assert.That(camera.Aim, Is.EqualTo(AimAngles.Home));
        });
    }

    /// <summary>
    /// A move let in under a state the camera has since left is refused as stale before the head is read, and the
    /// camera is never asked: the angle it would keep is read only once the camera is held.
    /// </summary>
    [Test]
    public async Task AMoveFromAStateLeft_IsRefused_AndNeverReadsTheHead()
    {
        var camera = new HeldCamera(stopsAt: AimAngles.Home);
        var inBoot = _states.Ticket;
        _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);
        await using var mcp = await InMemoryMcp.StartAsync(ToolsFor(camera), [], filters: Admitting.Under(inBoot));

        var result = await MoveAsync(mcp.Client, 20);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(MessageText.Template(CameraToolMessage.StateChanged)));
            Assert.That(camera.AimReads, Is.Zero);
            Assert.That(camera.Asked, Is.Zero);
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
        var camera = new HeldCamera(stopsAt: AimAngles.Home);
        camera.LetGo();
        await using var mcp = await ServedAsync(camera);
        var arguments = new Dictionary<string, object?> { ["degrees"] = JsonElement.Parse(degrees) };

        var result = await mcp.Client.CallToolAsync(Tool.Wire(), arguments).AsTask().WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo($"An error occurred invoking '{Tool.Wire()}'."));
            Assert.That(camera.Asked, Is.Zero);
        });
    }

    /// <summary>
    /// While a move is under way, the next is refused, naming the axis and where it is going, never reads the head,
    /// and never reaches the camera.
    /// </summary>
    [Test]
    public async Task AMoveWhileMoving_IsRefused_NamingTheMove()
    {
        var camera = new HeldCamera(stopsAt: Facing(12));
        await using var mcp = await ServedAsync(camera);
        var first = MoveAsync(mcp.Client, 30);
        await camera.Turning.WaitAsync(Patience);
        var turning = new CameraTurningHoles(axis.Wire(), 30);
        var readsBefore = camera.AimReads;

        var second = await MoveAsync(mcp.Client, -30);

        Assert.Multiple(() =>
        {
            Assert.That(TextOf(second), Is.EqualTo(MessageText.Format(CameraToolMessage.CameraTurning, turning)));
            Assert.That(camera.Asked, Is.EqualTo(1));
            Assert.That(camera.AimReads, Is.EqualTo(readsBefore), "the refused move read the head");
        });
        camera.LetGo();
        Assert.That(TextOf(await first), Is.EqualTo(Answered(Facing(30))));
    }

    /// <summary>
    /// Once the controller has left the head at pan 20 and tilt 10, a caller's move to 5 reaches the camera as one aim
    /// with the other axis it read, the head read once, after the camera was taken.
    /// </summary>
    [Test]
    public async Task AMove_ReachesTheCameraAsOneAim_KeepingTheAxisItRead()
    {
        var camera = new HeldCamera(stopsAt: AimAngles.Home);
        var work = new CameraWork(_states);
        var leftAt = new AimAngles(20, 10);
        using (await work.TakeWhenFreeAsync(CameraJob.AimAt(leftAt), _states.Ticket, CancellationToken.None))
        {
            camera.Place(leftAt);
            work.Free();
        }

        var tools = new CameraTools(EyeRanges, camera, _store, new FrameAddress("camera"), work,
            LonePartCalls.Create(), DefaultSettings.CaptureDeadline, DefaultSettings.AimDeadline);
        await using var mcp = await InMemoryMcp.StartAsync(tools.ServerTools, [], filters: Admitting.Now(_states));
        var move = MoveAsync(mcp.Client, 5);
        await camera.Turning.WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(camera.AimAsked, Is.EqualTo(Moved(leftAt, axis, 5)));
            Assert.That(camera.AimReads, Is.EqualTo(1));
        });
        camera.LetGo();
        await move;
    }

    /// <summary>
    /// The axis a move keeps is kept exactly when it sits inside its range, and is brought to the range's nearest end
    /// when the head was left outside it, in the same one aim.
    /// </summary>
    [TestCase(8, 8)]
    [TestCase(-10, -10)]
    [TestCase(30, 10)]
    [TestCase(-30, -10)]
    public async Task AMove_KeepsTheOtherAxisInsideItsRange_AndBringsItInsideWhenOutside(int kept, int reached)
    {
        var camera = new HeldCamera(stopsAt: AimAngles.Home);
        camera.Place(Facing(0, other: kept));
        camera.LetGo();
        var narrowOther = Other == AimAxis.Tilt
            ? EyeRanges with { Tilt = new AngleRange(-10, 10) }
            : EyeRanges with { Pan = new AngleRange(-10, 10) };
        await using var mcp = await ServedAsync(camera, narrowOther);

        var result = await MoveAsync(mcp.Client, 5);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.Not.True);
            Assert.That(camera.AimAsked, Is.EqualTo(Facing(5, other: reached)));
        });
    }

    /// <summary>A move past the range while the camera is moving is refused for the range, not for the move.</summary>
    [Test]
    public async Task AMovePastTheRangeWhileMoving_IsRefusedForTheRange()
    {
        var camera = new HeldCamera(stopsAt: Facing(12));
        await using var mcp = await ServedAsync(camera);
        var first = MoveAsync(mcp.Client, 30);
        await camera.Turning.WaitAsync(Patience);
        var pastLimit = new AimPastLimitHoles(axis.Wire(), 400, -35, 35);

        var second = await MoveAsync(mcp.Client, 400);

        Assert.That(TextOf(second), Is.EqualTo(MessageText.Format(CameraToolMessage.AimPastLimit, pastLimit)));
        camera.LetGo();
        await first;
    }

    /// <summary>Cancelling a move on the client reaches the camera, which stops at the angle it reached.</summary>
    [Test]
    public async Task ACancelledMove_StopsTheHead_WhereItReached()
    {
        var camera = new HeldCamera(stopsAt: Facing(12));
        await using var mcp = await ServedAsync(camera);

        var cancelled = await CancelAMoveAsync(mcp.Client, camera);

        Assert.Multiple(() =>
        {
            Assert.That(cancelled, Is.InstanceOf<OperationCanceledException>());
            Assert.That(camera.Aim, Is.EqualTo(Facing(12)));
        });
    }

    /// <summary>Once a move was cancelled, the camera is free, and takes the next.</summary>
    [Test]
    public async Task AfterACancelledMove_TheCameraTakesTheNext()
    {
        var camera = new HeldCamera(stopsAt: Facing(12));
        await using var mcp = await ServedAsync(camera);
        await CancelAMoveAsync(mcp.Client, camera);
        camera.LetGo();

        var next = await MoveOnceFreeAsync(mcp.Client, 20);

        Assert.Multiple(() =>
        {
            Assert.That(TextOf(next), Is.EqualTo(Answered(Facing(20))));
            Assert.That(camera.Aim, Is.EqualTo(Facing(20)));
        });
    }

    /// <summary>
    /// Asks until the camera no longer says it is still turning to the cancelled move's angle, since it is freed on
    /// the server's side a moment after it stops, and answers the first other answer.
    /// </summary>
    private async Task<CallToolResult> MoveOnceFreeAsync(McpClient client, int degrees)
    {
        var turning = new CameraTurningHoles(axis.Wire(), 30);
        var refusal = MessageText.Format(CameraToolMessage.CameraTurning, turning);
        using var patience = new CancellationTokenSource(Patience);
        while (true)
        {
            var answer = await MoveAsync(client, degrees);
            if (TextOf(answer) != refusal)
                return answer;
            await Task.Delay(TimeSpan.FromMilliseconds(10), patience.Token);
        }
    }

    /// <summary>
    /// A move under way when the camera leaves the state it was let in under is stopped at the head, though its
    /// caller never cancelled: the head stops where it reached, the call answers an error, and the camera is free for
    /// the next move.
    /// </summary>
    [Test]
    public async Task AMoveUnderWay_StopsWhereItReached_WhenItsStateEnds()
    {
        var camera = new HeldCamera(stopsAt: Facing(12));
        await using var mcp = await ServedAsync(camera);
        // Called with no timeout of its own, since the test waits its patience for the stop before it lets go.
        var arguments = new Dictionary<string, object?> { ["degrees"] = 30 };
        var move = mcp.Client.CallToolAsync(Tool.Wire(), arguments).AsTask();
        await camera.Turning.WaitAsync(Patience);

        _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);
        var stopped = await Task.WhenAny(camera.Cancelled, Task.Delay(Patience)) == camera.Cancelled;
        camera.LetGo();
        var result = await move;
        var reached = camera.Aim;

        var next = await MoveAsync(mcp.Client, 20);
        Assert.Multiple(() =>
        {
            Assert.That(stopped, Is.True, "The state ended, and the head kept turning.");
            Assert.That(reached, Is.EqualTo(Facing(12)));
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(next), Is.EqualTo(Answered(Facing(20))));
        });
    }

    /// <summary>The aim with this fixture's axis at these degrees and the other axis at its own.</summary>
    private AimAngles Facing(int degrees, int other = 0) => Moved(Moved(AimAngles.Home, axis, degrees), Other, other);

    /// <summary>This aim with one axis at these degrees and the other kept.</summary>
    private static AimAngles Moved(AimAngles aim, AimAxis on, int degrees) => on switch
    {
        AimAxis.Pan => aim with { PanDegrees = degrees },
        AimAxis.Tilt => aim with { TiltDegrees = degrees },
        _ => throw new ArgumentOutOfRangeException(nameof(on), on, null)
    };

    /// <summary>The answer of a move that left the head at this aim.</summary>
    private static string Answered(AimAngles aim)
    {
        var aimed = CameraAimedHoles.Of(aim);
        return MessageText.Format(CameraToolMessage.CameraAimed, aimed);
    }

    /// <summary>
    /// Starts a move to 30, cancels it on the client once the camera is moving, and waits until the camera has seen
    /// the cancellation. Gives back what the client's call threw.
    /// </summary>
    private async Task<Exception?> CancelAMoveAsync(McpClient client, HeldCamera camera)
    {
        using var cancel = new CancellationTokenSource();
        var move = MoveAsync(client, 30, cancel.Token);
        await camera.Turning.WaitAsync(Patience, CancellationToken.None);

        await cancel.CancelAsync();
        var thrown = await CaughtAsync(move);

        // The cancellation reaches the server as a message of its own, so the camera hears it a moment later.
        await camera.Cancelled.WaitAsync(Patience, CancellationToken.None);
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

    /// <summary>Finds this fixture's tool in the server's list.</summary>
    private async Task<McpClientTool> ListedAsync(McpClient client)
    {
        var tools = await client.ListToolsAsync();
        var listed = tools.SingleOrDefault(tool => tool.Name == Tool.Wire());
        Assert.That(listed, Is.Not.Null, $"{Tool.Wire()} isn't listed");
        return listed!;
    }

    /// <summary>
    /// Calls this fixture's tool with an angle, as the brain will. A call that never answers fails the test instead
    /// of hanging it.
    /// </summary>
    private async Task<CallToolResult> MoveAsync(
        McpClient client, int degrees, CancellationToken cancellationToken = default)
    {
        var arguments = new Dictionary<string, object?> { ["degrees"] = degrees };
        return await client.CallToolAsync(Tool.Wire(), arguments, cancellationToken: cancellationToken)
            .AsTask()
            .WaitAsync(Patience, CancellationToken.None);
    }

    /// <summary>
    /// The camera's tools for this camera, within these ranges or the eye's, keeping pictures in the test's store.
    /// </summary>
    private IEnumerable<McpServerTool> ToolsFor(ICamera camera, AimReach? ranges = null) =>
        new CameraTools(ranges ?? EyeRanges, camera, _store, new FrameAddress("camera"), new CameraWork(_states),
            LonePartCalls.Create(), DefaultSettings.CaptureDeadline, DefaultSettings.AimDeadline).ServerTools;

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
