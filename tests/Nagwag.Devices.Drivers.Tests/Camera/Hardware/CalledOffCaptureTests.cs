using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Tests.Camera.Feed;
using Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware;

/// <summary>
/// What the camera's port promises a caller who leaves, held against everything that fills it: the pretend stills, the
/// real adapter over a stand-in program, and the camera that can be kept open, at rest and while it opens.
/// </summary>
public sealed class CalledOffCaptureTests
{
    /// <summary>
    /// Begins a call that has a program running, and gives with it the way to end that program, well or badly.
    /// </summary>
    public delegate Task<(Task<CameraStill> Call, Action<bool> End)> BeginCall(CancellationToken callOff);

    /// <summary>Each camera with no heat of its own, with a still of it under way.</summary>
    private static IEnumerable<TestCaseData> CamerasWithoutHeat()
    {
        yield return new TestCaseData((BeginCall)BeginPretendStillAsync).SetArgDisplayNames("pretend still");
        yield return new TestCaseData((BeginCall)BeginRealStillAsync).SetArgDisplayNames("real still");
    }

    /// <summary>The camera that tells its own heat, with a call of it under way.</summary>
    private static IEnumerable<TestCaseData> CamerasWithTheirOwnHeat()
    {
        yield return new TestCaseData((BeginCall)BeginStillAtRestAsync).SetArgDisplayNames("at rest");
        yield return new TestCaseData((BeginCall)BeginProofThatOpensAsync).SetArgDisplayNames("opening");
    }

    /// <summary>Each camera that fills the port.</summary>
    private static IEnumerable<TestCaseData> Cameras() => [.. CamerasWithoutHeat(), .. CamerasWithTheirOwnHeat()];

    /// <summary>
    /// A still that is called off waits for its program, and is given all the same when it came whole, since whoever
    /// took it must still hear how warm the camera was.
    /// </summary>
    [TestCaseSource(nameof(CamerasWithoutHeat))]
    public async Task AStillThatIsCalledOff_ComesAllTheSame_OnceItsProgramIsGone(BeginCall begin)
    {
        var (waited, outcome) = await LeaveAsync(begin, endsWell: true);

        Assert.That(waited, Is.True, "the caller heard back before the program was gone");
        Assert.That(outcome, Is.Null, "the still never came");
    }

    /// <summary>
    /// A call that is called off waits for its program, and then gives no still, though the program ended well: this
    /// camera has told its heat of it already.
    /// </summary>
    [TestCaseSource(nameof(CamerasWithTheirOwnHeat))]
    public async Task ACallThatIsCalledOff_GivesNoStill_OnceItsProgramIsGone(BeginCall begin)
    {
        var (waited, outcome) = await LeaveAsync(begin, endsWell: true);

        Assert.That(waited, Is.True, "the caller heard back before the program was gone");
        Assert.That(outcome, Is.InstanceOf<OperationCanceledException>());
    }

    /// <summary>
    /// A call whose program ends badly after the call-off is that failure all the same, so a broken camera never counts
    /// as one that was only left.
    /// </summary>
    [TestCaseSource(nameof(Cameras))]
    public async Task ACallThatFailsAfterItsCallOff_IsStillTheFailure(BeginCall begin)
    {
        var (waited, outcome) = await LeaveAsync(begin, endsWell: false);

        Assert.That(waited, Is.True, "the caller heard back before the program was gone");
        Assert.That(outcome, Is.TypeOf<CaptureFailedException>());
    }

    /// <summary>Begins a call, leaves it, and only then ends its program this way.</summary>
    private static async Task<(bool Waited, Exception? Outcome)> LeaveAsync(BeginCall begin, bool endsWell)
    {
        using var callOff = new CancellationTokenSource();
        var (call, end) = await begin(callOff.Token);

        await callOff.CancelAsync();
        bool waited = await CameraBench.IsStillWaitingAsync(call);
        end(endsWell);
        return (waited, await CameraBench.OutcomeOfAsync(call));
    }

    /// <summary>A still of the pretend camera hardware, whose program runs on past the call-off.</summary>
    private static async Task<(Task<CameraStill> Call, Action<bool> End)> BeginPretendStillAsync(
        CancellationToken callOff)
    {
        var camera = new PretendCameraHardware();
        return await HeldAsync(camera, camera, callOff);
    }

    /// <summary>A single still of the camera that can be kept open, while it rests.</summary>
    private static async Task<(Task<CameraStill> Call, Action<bool> End)> BeginStillAtRestAsync(
        CancellationToken callOff)
    {
        var bench = new FeedBench();
        return await HeldAsync(bench.Hardware, bench.Stills, callOff);
    }

    /// <summary>A still of this camera, held by these pretend stills until the test ends it.</summary>
    private static async Task<(Task<CameraStill> Call, Action<bool> End)> HeldAsync(ICameraHardware camera,
        PretendCameraHardware stills, CancellationToken callOff)
    {
        var held = stills.HoldPastItsCallOff();
        var call = camera.CaptureStillAsync(PictureRequest.Usual, callOff);
        await CameraBench.ReachedAsync(held);
        return (call, End);

        void End(bool endsWell)
        {
            if (endsWell) held.Release();
            else held.Fail(CameraCause.ExitFailed);
        }
    }

    /// <summary>A still of the real adapter, over a program the test plays by hand.</summary>
    private static Task<(Task<CameraStill> Call, Action<bool> End)> BeginRealStillAsync(CancellationToken callOff)
    {
        List<FakeStillChild> started = [];
        var camera = new RpicamCameraHardware(new StillSettings(), RpicamLimits.Provisional, new FakeTimeProvider(),
            FakeStillChild.StartingInto(started), () => null);
        var call = camera.CaptureStillAsync(PictureRequest.Usual, callOff);
        Action<bool> end = endsWell => started.Single().Exit(endsWell ? 0 : 255, endsWell ? FakeStillChild.Jpeg : []);
        return Task.FromResult((call, end));
    }

    /// <summary>A proof that opens the camera, with no picture of it yet when its caller leaves.</summary>
    private static async Task<(Task<CameraStill> Call, Action<bool> End)> BeginProofThatOpensAsync(
        CancellationToken callOff)
    {
        var bench = new FeedBench();
        bench.Port.HoldClosings();
        var call = bench.Hardware.ProveAsync(callOff);
        var feed = await bench.FeedAsync(1);
        return (call, End);

        void End(bool endsWell)
        {
            if (!endsWell) feed.RefuseToEnd();
            bench.Port.LetClosingsGo();
        }
    }
}
