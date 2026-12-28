using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Frames.Strip;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Camera.Pace;
using Nagwag.Devices.Service.Tests.Frames.Strip;
using Nagwag.Devices.Service.Tests.Health.Fakes;
using Nagwag.Devices.Service.Tests.Tools.Fakes;
using Nagwag.Devices.Service.Tools;

namespace Nagwag.Devices.Service.Tests.Tools.Strip;

/// <summary>
/// The strip between the camera and the store, over a painter the test plays: both picture tools get it, a photo
/// always comes, and one whose state or caller went while it was drawn is never kept.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class StrippedPhotoTests : IDisposable
{
    private const string Ordinary = "camera_capture_frame";
    private const string Adjusted = "camera_capture_adjusted";
    private const string NotPutOn =
        " The louis-agent Eye strip couldn't be put on this photo. The photo itself is complete.";

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);
    private static readonly FrameAddress GateCamera = new("gate-camera");

    private readonly FrameStore _store = new(FrameLimits.Default, TimeProvider.System);
    private readonly CameraStates _states = new(TimeProvider.System);
    private readonly PretendCamera _camera;

    /// <summary>What happens while the camera takes a photo, nothing unless a test says so.</summary>
    private Action _asAPhotoIsTaken = () => { };

    /// <summary>The camera stamps each photo as it takes it, and that is when the test's own act happens.</summary>
    public StrippedPhotoTests() => _camera = new PretendCamera { Clock = new TellingClock(() => _asAPhotoIsTaken()) };

    /// <summary>The store's timer and the state's lease go with them.</summary>
    public void Dispose()
    {
        _store.Dispose();
        _states.Dispose();
    }

    /// <summary>
    /// The link's size is that of the bytes with the strip, a program reads both heights, and the words say nothing of
    /// a strip that is there.
    /// </summary>
    [TestCase(Ordinary)]
    [TestCase(Adjusted)]
    public async Task APhotoWithItsStrip_IsTheOneThatIsKept(string tool)
    {
        var rig = new FrameStripRig(_ => FrameStripRig.Painted);
        await using var mcp = await ServedAsync(rig.Strip);

        var answer = await CallAsync(mcp, tool);

        var link = LinkOf(answer);
        var read = await ReadAsync(mcp, link);
        Assert.Multiple(() =>
        {
            Assert.That(read, Is.EqualTo(FrameStripRig.Painted.Jpeg.ToArray()));
            Assert.That(link.Size, Is.EqualTo(FrameStripRig.Painted.Jpeg.Length));
            Assert.That(FrameReply.FindIn(link.Meta)?.Strip, Is.EqualTo(new StripReply(StripOutcome.PutOn, 61, 1296)));
            Assert.That(TextOf(answer), Does.Not.Contain("strip"));
        });
    }

    /// <summary>A strip that can't be drawn leaves the very photo, and both the words and the values say so.</summary>
    [TestCase(Ordinary)]
    [TestCase(Adjusted)]
    public async Task AStripThatCannotBeDrawn_LeavesThePhotoAsItWas(string tool)
    {
        var rig = new FrameStripRig(_ => throw new InvalidOperationException());
        await using var mcp = await ServedAsync(rig.Strip);

        var answer = await CallAsync(mcp, tool);

        await AssertPlainPhotoAsync(mcp, answer, StripOutcome.NotPutOn, NotPutOn);
    }

    /// <summary>A strip that is late leaves the photo coming after its two seconds.</summary>
    [Test]
    public async Task AStripThatIsLate_LeavesThePhotoAsItWas()
    {
        var rig = new FrameStripRig(HoldUntilStopped);
        await using var mcp = await ServedAsync(rig.Strip);

        var answer = await rig.RunOutOfTimeAsync(CallAsync(mcp, Ordinary));

        await AssertPlainPhotoAsync(mcp, answer, StripOutcome.NotPutOn, NotPutOn);
    }

    /// <summary>
    /// A photo that took nearly all of its call's time comes at once, without a strip and with nothing drawn.
    /// </summary>
    [TestCase(Ordinary)]
    [TestCase(Adjusted)]
    public async Task ASlowPhoto_ComesWithoutAStrip(string tool)
    {
        var rig = new FrameStripRig(_ => FrameStripRig.Painted);
        _asAPhotoIsTaken = () => rig.Clock.Advance(TimeSpan.FromSeconds(9.6));
        await using var mcp = await ServedAsync(rig.Strip);

        var answer = await CallAsync(mcp, tool);

        await AssertPlainPhotoAsync(mcp, answer, StripOutcome.NotPutOn, NotPutOn);
        Assert.That(rig.Painter.Calls, Is.Zero);
    }

    /// <summary>A strip under a slow photo gets only what is left of the call's time.</summary>
    [TestCase(Ordinary)]
    [TestCase(Adjusted)]
    public async Task AStripUnderASlowPhoto_GetsTheTimeThatIsLeft(string tool)
    {
        var rig = new FrameStripRig(HoldUntilStopped);
        _asAPhotoIsTaken = () => rig.Clock.Advance(TimeSpan.FromSeconds(8.75));
        await using var mcp = await ServedAsync(rig.Strip);

        var answer = await rig.RunOutOfTimeAsync(CallAsync(mcp, tool), TimeSpan.FromSeconds(1.25));

        await AssertPlainPhotoAsync(mcp, answer, StripOutcome.NotPutOn, NotPutOn);
    }

    /// <summary>A device whose strip is switched off says so, which isn't the same as one that couldn't.</summary>
    [Test]
    public async Task ASwitchedOffStrip_IsSaidToBe()
    {
        await using var mcp = await ServedAsync(strip: null);

        var answer = await CallAsync(mcp, Ordinary);

        await AssertPlainPhotoAsync(mcp, answer, StripOutcome.SwitchedOff,
            " The louis-agent Eye strip is switched off on this Eye, so this photo has none.");
    }

    /// <summary>
    /// While a strip is drawn the camera is free: the next caller gets a photo at once, without a strip, since the
    /// painter has one photo at a time.
    /// </summary>
    [Test]
    public async Task WhileAStripIsDrawn_TheCameraIsFree()
    {
        var letGo = new ManualResetEventSlim();
        var rig = new FrameStripRig(_ =>
        {
            letGo.Wait(FrameStripRig.Hold);
            return FrameStripRig.Painted;
        });
        await using var mcp = await ServedAsync(rig.Strip);
        var first = CallAsync(mcp, Ordinary);
        await rig.Painter.WaitUntilBegunAsync();

        var second = await CallAsync(mcp, Ordinary);
        letGo.Set();

        Assert.That(OutcomeOf(second), Is.EqualTo(StripOutcome.NotPutOn));
        Assert.That(OutcomeOf(await first), Is.EqualTo(StripOutcome.PutOn));
        Assert.That(_camera.Requests, Has.Count.EqualTo(2));
    }

    /// <summary>
    /// A photo whose state ends while its strip is drawn is never kept, and its caller is asked to try again, just as
    /// when it ends while the photo is taken.
    /// </summary>
    [Test]
    public async Task AStateThatEndsWhileItIsDrawn_KeepsNoPhoto()
    {
        var rig = new FrameStripRig(HoldUntilStopped);
        var gate = await GateAsync();
        await using var mcp = await ServedAsync(rig.Strip, filters => filters.CallToolFilters.Add(gate.Guard));
        var asked = CallAsync(mcp, Ordinary);
        await rig.Painter.WaitUntilBegunAsync();

        LeaveTheState();

        AssertCutOff(await asked);
    }

    /// <summary>
    /// A photo that comes without its strip in the very moment its state ends isn't kept either: the strip's log ends
    /// the state here, when nothing waits for the painter any more, or when the photo left no time to draw.
    /// </summary>
    [Test]
    public async Task AStateThatEndsAsThePhotoComesBack_KeepsNoPhoto([Values] bool leavesNoTime)
    {
        var log = new TellingLogger(LeaveTheState);
        var rig = new FrameStripRig(_ => throw new InvalidOperationException(), log: log);
        if (leavesNoTime) _asAPhotoIsTaken = () => rig.Clock.Advance(TimeSpan.FromSeconds(9.6));
        var gate = await GateAsync();
        await using var mcp = await ServedAsync(rig.Strip, filters => filters.CallToolFilters.Add(gate.Guard));

        AssertCutOff(await CallAsync(mcp, Ordinary));
    }

    /// <summary>A caller who leaves while the strip is drawn leaves no photo behind.</summary>
    [Test]
    public async Task ACallerWhoLeavesWhileItIsDrawn_LeavesNoPhoto()
    {
        // The first drawing holds by its number, so nothing the test does later can let it through early.
        var drawings = 0;
        var rig = new FrameStripRig(token =>
            Interlocked.Increment(ref drawings) == 1 ? HoldUntilStopped(token) : FrameStripRig.Painted);
        await using var mcp = await ServedAsync(rig.Strip);
        using var leave = new CancellationTokenSource();
        var asked = mcp.Client.CallToolAsync(Ordinary, cancellationToken: leave.Token).AsTask();
        await rig.Painter.WaitUntilBegunAsync();

        await leave.CancelAsync();
        await rig.Painter.WaitUntilEndedAsync();

        Assert.That(async () => await asked.WaitAsync(Patience), Throws.InstanceOf<OperationCanceledException>());
        // Another photo is let through whole, so whatever the first would have kept is kept by now.
        await CallAsync(mcp, Ordinary);
        Assert.That(_store.Count, Is.EqualTo(1));
    }

    /// <summary>Paints nothing until its token ends, and then hands a picture back all the same.</summary>
    private static PaintedStrip HoldUntilStopped(CancellationToken token)
    {
        token.WaitHandle.WaitOne(FrameStripRig.Hold);
        return FrameStripRig.Painted;
    }

    /// <summary>Has the camera leave the state every call here is let in under.</summary>
    private void LeaveTheState() => _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);

    /// <summary>The camera's two tools over this strip, each call let in by these filters or the state now.</summary>
    private Task<InMemoryMcp> ServedAsync(FrameStrip? strip, Action<McpRequestFilters>? filters = null)
    {
        var work = new CameraWork(_states, TimeProvider.System);
        var tools = new CameraTools(_camera, _store, GateCamera, work, LonePartCalls.Create(), OpenPace.Create(),
            new CameraOptions().CaptureDeadline, turns: true, PictureRequest.Usual)
        { Strip = strip };
        return InMemoryMcp.StartAsync(tools.ServerTools, [new FrameResource(_store, GateCamera)],
            filters: filters ?? Admitting.Now(_states));
    }

    /// <summary>The real gate, which lets a picture in in every state and cuts it off when its state ends.</summary>
    private async Task<ToolGate> GateAsync()
    {
        HealthRegister.Source[] parts =
        [
            new(_camera, [DevicePart.CameraModule, DevicePart.HeadPosition]), new(_store, [DevicePart.FrameStore])
        ];
        var register = new HealthRegister(DeviceProfile.Camera, parts, NullLogger<HealthRegister>.Instance);
        await register.RefreshAsync(CancellationToken.None);
        var allowed = new HashSet<DeviceAction> { DeviceAction.CameraCaptureFrame };
        var permissions = new CallPermissions(allowed, Enum.GetValues<DeviceAction>().ToHashSet());
        return new ToolGate(_states, permissions, register, NullLogger<ToolGate>.Instance);
    }

    /// <summary>The call was cut off by the state's end, and nothing is linked or kept.</summary>
    private void AssertCutOff(CallToolResult answer) => Assert.Multiple(() =>
    {
        Assert.That(TextOf(answer), Is.EqualTo(MessageText.Template(GateToolMessage.StateChangedDuringCall)));
        Assert.That(RefusalNote.FindIn(answer.Meta), Is.EqualTo(ToolRefusal.StateChanged));
        Assert.That(answer.Content.OfType<ResourceLinkBlock>(), Is.Empty);
        Assert.That(_store.Count, Is.Zero);
    });

    /// <summary>The photo is byte for byte the camera's own, and says why it has no strip.</summary>
    private static async Task AssertPlainPhotoAsync(
        InMemoryMcp mcp, CallToolResult answer, StripOutcome why, string words)
    {
        var link = LinkOf(answer);
        var read = await ReadAsync(mcp, link);
        Assert.Multiple(() =>
        {
            Assert.That(read, Is.EqualTo(File.ReadAllBytes(Night001)));
            Assert.That(link.Size, Is.EqualTo(read.Length));
            Assert.That(FrameReply.FindIn(link.Meta)?.Strip, Is.EqualTo(new StripReply(why, 0, 0)));
            Assert.That(TextOf(answer), Does.Contain($"facing pan 0 and tilt 0 degrees.{words}"));
        });
    }

    /// <summary>The picture the pretend camera shows until told otherwise.</summary>
    private static string Night001 => Path.Combine(AppContext.BaseDirectory, "Camera", "Pictures", "night-001.jpg");

    /// <summary>Calls a tool with no arguments; one that never answers fails the test.</summary>
    private static Task<CallToolResult> CallAsync(InMemoryMcp mcp, string tool) =>
        mcp.Client.CallToolAsync(tool).AsTask().WaitAsync(Patience);

    /// <summary>The bytes behind a link.</summary>
    private static async Task<byte[]> ReadAsync(InMemoryMcp mcp, ResourceLinkBlock link)
    {
        var read = await mcp.Client.ReadResourceAsync(link.Uri);
        return ((BlobResourceContents)read.Contents.Single()).DecodedData.ToArray();
    }

    /// <summary>The one link a photo answers.</summary>
    private static ResourceLinkBlock LinkOf(CallToolResult answer) =>
        answer.Content.OfType<ResourceLinkBlock>().Single();

    /// <summary>What a program reads of the strip.</summary>
    private static StripOutcome? OutcomeOf(CallToolResult answer) =>
        FrameReply.FindIn(LinkOf(answer).Meta)?.Strip.Outcome;

    /// <summary>The words of an answer.</summary>
    private static string TextOf(CallToolResult answer) => answer.Content.OfType<TextContentBlock>().Single().Text;

    /// <summary>The real clock, which does this each time somebody asks it the time.</summary>
    private sealed class TellingClock(Action asked) : TimeProvider
    {
        /// <summary>Does what the test gave it, and tells the time.</summary>
        public override DateTimeOffset GetUtcNow()
        {
            asked();
            return base.GetUtcNow();
        }
    }

    /// <summary>A log that does this as a line is written.</summary>
    private sealed class TellingLogger(Action told) : ILogger<FrameStrip>
    {
        /// <summary>Does what the test gave it.</summary>
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? error,
            Func<TState, Exception?, string> words) => told();

        /// <summary>Every line is taken.</summary>
        public bool IsEnabled(LogLevel level) => true;

        /// <summary>It keeps no scopes.</summary>
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;
    }
}
