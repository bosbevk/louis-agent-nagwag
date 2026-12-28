using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.Messages.Camera.Holes;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Camera;
using Nagwag.Devices.Service.Tests.Camera.Pace;
using Nagwag.Devices.Service.Tests.Frames.Strip;
using Nagwag.Devices.Service.Tests.Gate.Fakes;
using Nagwag.Devices.Service.Tests.Health.Fakes;
using Nagwag.Devices.Service.Tests.Tools.Fakes;
using Nagwag.Devices.Service.Tools;

namespace Nagwag.Devices.Service.Tests.Tools;

/// <summary>
/// The camera's picture tool, listed and called through a real MCP client, and its picture read back through the
/// link it answers. The camera does one thing at a time: a picture waits for no turn, and no turn for a picture.
/// </summary>
public class CaptureFrameTests
{
    private const string CaptureFrame = "camera_capture_frame";
    private const string SetPan = "camera_set_pan";

    private static readonly AimReach EyeRanges = new(new AngleRange(-35, 35), new AngleRange(-35, 35));
    private static readonly FrameAddress GateCamera = new("gate-camera");

    /// <summary>The camera's settings at their defaults, for the tools' deadlines.</summary>
    private static readonly CameraOptions DefaultSettings = new();

    /// <summary>How long a test waits for what the server does on its own, such as a cancellation arriving.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private FakeTimeProvider _clock = null!;
    private FrameStore _store = null!;
    private CameraStates _states = null!;

    /// <summary>
    /// A store with the real limits, on a clock that moves only when a test moves it, and the camera's state.
    /// </summary>
    [SetUp]
    public void SetUp()
    {
        _clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 6, 21, 30, 5, TimeSpan.Zero));
        _store = new FrameStore(FrameLimits.Default, _clock);
        _states = new CameraStates(_clock);
    }

    /// <summary>The store's timer and the state's lease go with them.</summary>
    [TearDown]
    public void TearDown()
    {
        _store.Dispose();
        _states.Dispose();
    }

    /// <summary>
    /// The tool is listed under its wire name and title: it only looks, destroys nothing, keeps a new picture each
    /// time, and reaches the world outside.
    /// </summary>
    [Test]
    public async Task TheList_NamesCaptureFrame_WithItsTitleAndHints()
    {
        await using var mcp = await ServedAsync(new PretendCamera());

        var tools = await mcp.Client.ListToolsAsync();
        var tool = tools.SingleOrDefault(listed => listed.Name == CaptureFrame);

        Assert.That(tool, Is.Not.Null, $"{CaptureFrame} isn't listed");
        var hints = tool!.ProtocolTool.Annotations;
        Assert.Multiple(() =>
        {
            Assert.That(tool.ProtocolTool.Title, Is.EqualTo("camera.capture_frame"));
            Assert.That(hints?.ReadOnlyHint, Is.True);
            Assert.That(hints?.DestructiveHint, Is.False);
            Assert.That(hints?.IdempotentHint, Is.False);
            Assert.That(hints?.OpenWorldHint, Is.True);
        });
    }

    /// <summary>
    /// A picture answers a link to its address, a JPEG of its own size, and a line with when it was taken, in UTC,
    /// and both angles the camera faced.
    /// </summary>
    [Test]
    public async Task APicture_AnswersItsLink_AndWhenAndWhereItWasTaken()
    {
        var camera = new PretendCamera { Clock = _clock };
        await camera.AimAtAsync(new AimAngles(20, -5), CancellationToken.None);
        await using var mcp = await ServedAsync(camera);
        var taken = new FrameTakenHoles("2026-12-06T21:30:05Z", 20, -5);

        var result = await CaptureAsync(mcp.Client);

        var link = result.Content.OfType<ResourceLinkBlock>().Single();
        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.Not.True);
            Assert.That(link.Uri, Does.Match("^nagwag://camera/gate-camera/frames/[A-Za-z0-9_-]{22}$"));
            Assert.That(link.MimeType, Is.EqualTo("image/jpeg"));
            Assert.That(link.Size, Is.EqualTo(Night001().Length));
            Assert.That(TextOf(result), Does.StartWith(MessageText.Format(CameraToolMessage.FrameTaken, taken)));
            Assert.That(TextOf(result), Does.Contain("2026-12-06T21:30:05Z").And.Contain("20"));
        });
    }

    /// <summary>
    /// A device that turns says where its camera faced, even when its head reaches nowhere but home: its kind decides
    /// the words, never the reach.
    /// </summary>
    [Test]
    public async Task APictureOfADeviceThatTurns_SaysWhereItFaced_EvenWhenItReachesHomeAlone()
    {
        await using var mcp = await ServedAsync(new CameraWithReach(CameraWithReach.HomeAlone));

        var result = await CaptureAsync(mcp.Client);

        Assert.That(TextOf(result), Does.Contain(", facing pan 0 and tilt 0 degrees."));
    }

    /// <summary>The tool asks for the camera's usual picture, with no focus of its own.</summary>
    [Test]
    public async Task APicture_IsAskedForAsTheUsualOne()
    {
        var camera = new PretendCamera();
        await using var mcp = await ServedAsync(camera);

        await CaptureAsync(mcp.Client);

        Assert.That(camera.Requests.Single(), Is.SameAs(PictureRequest.Usual));
    }

    /// <summary>
    /// The picture is kept with the state and the generation of the ticket its call was let in under, and the stamp
    /// stays when the camera moves on.
    /// </summary>
    [Test]
    public async Task APicture_IsStamped_WithTheTicketItWasLetInUnder()
    {
        _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);
        _states.TryChange(StateInput.PresenceSensed(isNewVisit: true), out _);
        var inDetection = _states.Ticket;
        await using var mcp = await ServedAsync(new PretendCamera());

        var link = LinkOf(await CaptureAsync(mcp.Client));
        _states.TryChange(StateInput.PresenceGone(drivingEventAccepted: false), out _);

        Assert.That(GateCamera.TryRead(link.Uri, out var id), Is.True);
        Assert.That(_store.TryFindStamp(id, out var stamp), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(inDetection.State, Is.EqualTo(OperatingState.Detection));
            Assert.That(_states.Current, Is.Not.EqualTo(OperatingState.Detection));
            Assert.That(stamp,
                Is.EqualTo(new FrameStamp(OperatingState.Detection, inDetection.Generation, IsAdjusted: false)));
        });
    }

    /// <summary>Reading the link answers the very picture the pretend camera showed.</summary>
    [Test]
    public async Task ReadingTheLink_AnswersThePictureTheCameraShowed()
    {
        await using var mcp = await ServedAsync(new PretendCamera());

        var link = LinkOf(await CaptureAsync(mcp.Client));
        var read = await mcp.Client.ReadResourceAsync(link.Uri);

        Assert.That(((BlobResourceContents)read.Contents.Single()).DecodedData.ToArray(), Is.EqualTo(Night001()));
    }

    /// <summary>
    /// A camera that writes every picture into the same buffer can't change one already kept: the first link still
    /// reads the first picture after the second is taken.
    /// </summary>
    [Test]
    public async Task APictureKept_IsItsOwn_WhenTheCameraReusesItsBuffer()
    {
        var camera = new ReusingCamera(64);
        await using var mcp = await ServedAsync(camera);

        var first = LinkOf(await CaptureAsync(mcp.Client));
        var second = LinkOf(await CaptureAsync(mcp.Client));
        var firstRead = BytesOf(await mcp.Client.ReadResourceAsync(first.Uri));
        var secondRead = BytesOf(await mcp.Client.ReadResourceAsync(second.Uri));

        Assert.Multiple(() =>
        {
            Assert.That(firstRead, Is.EqualTo(camera.Picture(1)));
            Assert.That(secondRead, Is.EqualTo(camera.Picture(2)));
        });
    }

    /// <summary>
    /// A picture larger than the store keeps is refused, naming its size and the cap, and isn't kept.
    /// </summary>
    [Test]
    public async Task APictureLargerThanTheStoreKeeps_IsRefused_AndNothingIsKept()
    {
        const int tooLarge = 16 * 1024 * 1024 + 1;
        await using var mcp = await ServedAsync(new ReusingCamera(tooLarge));
        var refusal = new FrameTooLargeHoles(tooLarge, FrameLimits.Default.MaxBytes);

        var result = await CaptureAsync(mcp.Client);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(MessageText.Format(CameraToolMessage.FrameTooLarge, refusal)));
            Assert.That(result.Content.OfType<ResourceLinkBlock>(), Is.Empty);
            Assert.That(_store.Count, Is.Zero);
        });
    }

    /// <summary>
    /// A picture that reaches its tool with no ticket from the gate is the device's own defect: the caller reads the
    /// gate's one fixed failure, the gate logs why, and the camera is never asked.
    /// </summary>
    [Test]
    public async Task APictureWithNoTicket_IsTheDevicesDefect_AndTheCameraIsNotAsked()
    {
        var camera = new HeldCamera(stopsAt: new AimAngles(0, 0));
        using var gate = new TicketLosingGate();
        await using var mcp = await ServedAsync(camera, gate.Filters);

        var result = await CaptureAsync(mcp.Client);

        Assert.Multiple(() =>
        {
            gate.AssertFailedWithNoTicket(DeviceTool.CameraCaptureFrame, result);
            Assert.That(camera.CapturesAsked, Is.Zero);
            Assert.That(_store.Count, Is.Zero);
        });
    }

    /// <summary>A picture let in under a state the camera has since left is refused as stale; none is taken.</summary>
    [Test]
    public async Task APictureFromAStateLeft_IsRefused_AndNoneIsTaken()
    {
        var camera = new HeldCamera(stopsAt: new AimAngles(0, 0));
        var inBoot = _states.Ticket;
        _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);
        await using var mcp = await ServedAsync(camera, Admitting.Under(inBoot));

        var result = await CaptureAsync(mcp.Client);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(MessageText.Template(CameraToolMessage.StateChanged)));
            Assert.That(RefusalNote.FindIn(result.Meta), Is.EqualTo(ToolRefusal.StateChanged));
            Assert.That(camera.CapturesAsked, Is.Zero);
            Assert.That(_store.Count, Is.Zero);
        });
    }

    /// <summary>While a pan is under way, a picture is refused, naming the turn, and the camera isn't asked.</summary>
    [Test]
    public async Task APictureWhileTurning_IsRefused_NamingTheTurn()
    {
        var camera = new HeldCamera(stopsAt: new AimAngles(12, 0));
        await using var mcp = await ServedAsync(camera);
        var pan = PanAsync(mcp.Client, 30);
        await camera.Turning.WaitAsync(Patience);
        var turning = new CameraTurningHoles("pan", 30);

        var result = await CaptureAsync(mcp.Client);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(MessageText.Format(CameraToolMessage.CameraTurning, turning)));
            Assert.That(camera.CapturesAsked, Is.Zero);
        });
        camera.LetGo();
        await pan;
    }

    /// <summary>While a picture is being taken, a pan is refused, and so is a second one, each saying why.</summary>
    [Test]
    public async Task APanOrAPictureWhileCapturing_IsRefused_SayingAPictureIsBeingTaken()
    {
        var camera = new HeldCamera(stopsAt: new AimAngles(12, 0));
        await using var mcp = await ServedAsync(camera);
        var capture = CaptureAsync(mcp.Client);
        await camera.Capturing.WaitAsync(Patience);
        var capturing = MessageText.Template(CameraToolMessage.CameraCapturing);

        var pan = await PanAsync(mcp.Client, 20);
        var second = await CaptureAsync(mcp.Client);

        Assert.Multiple(() =>
        {
            Assert.That(pan.IsError, Is.True);
            Assert.That(TextOf(pan), Is.EqualTo(capturing));
            Assert.That(second.IsError, Is.True);
            Assert.That(TextOf(second), Is.EqualTo(capturing));
            Assert.That(camera.Asked, Is.Zero);
            Assert.That(camera.CapturesAsked, Is.EqualTo(1));
        });
        camera.LetGo();
        Assert.That((await capture).IsError, Is.Not.True);
    }

    /// <summary>
    /// A picture a deaf camera answers only after the camera left the state the call was let in under is never kept
    /// or answered: behind the real gate, the caller is asked again, and the store holds nothing.
    /// </summary>
    [Test]
    public async Task APictureAnsweredAfterItsStateEnded_IsAskedAgain_AndNothingIsKept()
    {
        var camera = new HeldCamera(stopsAt: new AimAngles(0, 0), deaf: true);
        var gate = await GateOverAsync(camera);
        await using var mcp = await ServedAsync(camera, filters => filters.CallToolFilters.Add(gate.Guard));
        var capture = CaptureAsync(mcp.Client);
        await camera.Capturing.WaitAsync(Patience);

        _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);
        camera.LetGo();
        var result = await capture;

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(MessageText.Template(GateToolMessage.StateChangedDuringCall)));
            Assert.That(result.Content.OfType<ResourceLinkBlock>(), Is.Empty);
            Assert.That(_store.Count, Is.Zero);
        });
    }

    /// <summary>
    /// A picture under way when the camera leaves the state it was let in under is stopped at the camera, though its
    /// caller never cancelled: the call answers an error, with no link, and nothing is kept.
    /// </summary>
    [Test]
    public async Task APictureUnderWay_IsStoppedAtTheCamera_WhenItsStateEnds()
    {
        var camera = new HeldCamera(stopsAt: new AimAngles(0, 0));
        await using var mcp = await ServedAsync(camera);
        // Called with no timeout of its own, since the test waits its patience for the stop before it lets go.
        var capture = mcp.Client.CallToolAsync(CaptureFrame).AsTask();
        await camera.Capturing.WaitAsync(Patience);

        _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);
        var stopped = await Task.WhenAny(camera.Cancelled, Task.Delay(Patience)) == camera.Cancelled;
        camera.LetGo();
        var result = await capture;

        Assert.Multiple(() =>
        {
            Assert.That(stopped, Is.True, "The state ended, and the camera's picture went on.");
            Assert.That(result.IsError, Is.True);
            Assert.That(result.Content.OfType<ResourceLinkBlock>(), Is.Empty);
            Assert.That(_store.Count, Is.Zero);
        });
    }

    /// <summary>A picture whose call is cancelled frees the camera, which takes the next job.</summary>
    [Test]
    public async Task ACancelledPicture_FreesTheCamera_ForTheNextJob()
    {
        var camera = new HeldCamera(stopsAt: new AimAngles(12, 0));
        await using var mcp = await ServedAsync(camera);
        using var cancel = new CancellationTokenSource();
        var capture = CaptureAsync(mcp.Client, cancel.Token);
        await camera.Capturing.WaitAsync(Patience);

        await cancel.CancelAsync();
        Assert.That(async () => await capture, Throws.InstanceOf<OperationCanceledException>());
        await camera.Cancelled.WaitAsync(Patience);
        camera.LetGo();
        var next = await PanOnceFreeAsync(mcp.Client, 20);

        Assert.Multiple(() =>
        {
            Assert.That(next.IsError, Is.Not.True);
            Assert.That(camera.Aim, Is.EqualTo(new AimAngles(20, 0)));
        });
    }

    /// <summary>
    /// While a photo that was called off still runs, the next caller hears that the camera is taking a picture. Once it
    /// has ended they get their own, and the one nobody waits for is never kept.
    /// </summary>
    [Test]
    public async Task APhotoCalledOffThatRunsOn_KeepsTheCameraBusy_AndIsNeverKept()
    {
        var camera = new HeldCamera(stopsAt: new AimAngles(12, 0), deaf: true);
        await using var mcp = await ServedAsync(camera);
        using var leave = new CancellationTokenSource();
        var left = CaptureAsync(mcp.Client, leave.Token);
        await camera.Capturing.WaitAsync(Patience);
        await leave.CancelAsync();
        Assert.That(async () => await left, Throws.InstanceOf<OperationCanceledException>());
        await camera.CalledOff.WaitAsync(Patience);

        var whileItRuns = await CaptureAsync(mcp.Client);
        var askedWhileItRan = camera.CapturesAsked;
        camera.LetGo();
        await PanOnceFreeAsync(mcp.Client, 20);
        var keptOfIt = _store.Count;
        var own = await CaptureAsync(mcp.Client);

        Assert.Multiple(() =>
        {
            Assert.That(whileItRuns.IsError, Is.True);
            Assert.That(TextOf(whileItRuns),
                Is.EqualTo("The camera is taking a picture. Ask again once it has taken it."));
            Assert.That(askedWhileItRan, Is.EqualTo(1), "a second picture was asked for beside the first");
            Assert.That(keptOfIt, Is.Zero, "the picture nobody waits for was kept");
            Assert.That(own.IsError, Is.Not.True);
            Assert.That(camera.CapturesAsked, Is.EqualTo(2));
            Assert.That(_store.Count, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// Asks until the camera no longer says it is taking a picture, since it is freed on the server's side a moment
    /// after the cancelled picture stops, and answers the first other answer.
    /// </summary>
    private static async Task<CallToolResult> PanOnceFreeAsync(McpClient client, int degrees)
    {
        var refusal = MessageText.Template(CameraToolMessage.CameraCapturing);
        using var patience = new CancellationTokenSource(Patience);
        while (true)
        {
            var answer = await PanAsync(client, degrees);
            if (TextOf(answer) != refusal)
                return answer;
            await Task.Delay(TimeSpan.FromMilliseconds(10), patience.Token);
        }
    }

    /// <summary>
    /// A server with the camera's tools and the frame resource on this test's store, every call let in under the
    /// camera's state now, and a client.
    /// </summary>
    private Task<InMemoryMcp> ServedAsync(ICamera camera) => ServedAsync(camera, Admitting.Now(_states));

    /// <summary>The same server, its calls let in, or not, by these filters.</summary>
    private Task<InMemoryMcp> ServedAsync(ICamera camera, Action<McpRequestFilters>? filters)
    {
        var work = new CameraWork(_states, _clock);
        var calls = LonePartCalls.Create();
        var head = new HeadTools(EyeRanges, camera, work, calls, DefaultSettings.AimDeadline);
        var tools = new CameraTools(camera, _store, GateCamera, work, calls, OpenPace.Create(),
            DefaultSettings.CaptureDeadline, turns: true, PictureRequest.Usual, FrameStripRig.CreateWordless());
        return InMemoryMcp.StartAsync([.. head.ServerTools, .. tools.ServerTools],
            [new FrameResource(_store, GateCamera)], filters: filters);
    }

    /// <summary>Asks for a picture, as the brain will; a call that never answers fails the test.</summary>
    private static async Task<CallToolResult> CaptureAsync(
        McpClient client, CancellationToken cancellationToken = default) =>
        await client.CallToolAsync(CaptureFrame, cancellationToken: cancellationToken).AsTask().WaitAsync(Patience);

    /// <summary>Calls the pan tool with an angle; a call that never answers fails the test.</summary>
    private static async Task<CallToolResult> PanAsync(McpClient client, int degrees)
    {
        var arguments = new Dictionary<string, object?> { ["degrees"] = degrees };
        return await client.CallToolAsync(SetPan, arguments).AsTask().WaitAsync(Patience);
    }

    /// <summary>The one link a picture answers.</summary>
    private static ResourceLinkBlock LinkOf(CallToolResult result) =>
        result.Content.OfType<ResourceLinkBlock>().Single();

    /// <summary>
    /// The real gate in front of the picture tool, which it lets in in every state, over a register this camera and
    /// the test's store have answered.
    /// </summary>
    private async Task<ToolGate> GateOverAsync(ICamera camera)
    {
        HealthRegister.Source[] parts =
        [
            new(camera, [DevicePart.CameraModule, DevicePart.HeadPosition]),
            new(_store, [DevicePart.FrameStore])
        ];
        var register = new HealthRegister(DeviceProfile.Camera, parts, NullLogger<HealthRegister>.Instance);
        await register.RefreshAsync(CancellationToken.None);
        var alwaysAllowed = new HashSet<DeviceAction> { DeviceAction.CameraCaptureFrame };
        var leaseBound = Enum.GetValues<DeviceAction>().ToHashSet();
        var permissions = new CallPermissions(alwaysAllowed, leaseBound);
        return new ToolGate(_states, permissions, register, NullLogger<ToolGate>.Instance);
    }

    /// <summary>The bytes of the one blob a read answers.</summary>
    private static byte[] BytesOf(ReadResourceResult read) =>
        ((BlobResourceContents)read.Contents.Single()).DecodedData.ToArray();

    /// <summary>The words of a result, all in one.</summary>
    private static string TextOf(CallToolResult result) =>
        string.Concat(result.Content.OfType<TextContentBlock>().Select(block => block.Text));

    /// <summary>The pretend camera's first night picture, as it lies beside the tests.</summary>
    private static byte[] Night001() =>
        File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Camera", "Pictures", "night-001.jpg"));
}
