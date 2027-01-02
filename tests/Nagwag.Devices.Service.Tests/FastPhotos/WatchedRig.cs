using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Open;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Contract.Kept;
using Nagwag.Devices.Contract.Time;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Camera.Watching;
using Nagwag.Devices.Service.FastPhotos;
using Nagwag.Devices.Service.FastPhotos.Keeping;
using Nagwag.Devices.Service.Frames.Strip;
using Nagwag.Devices.Service.Frames.Strip.Warming;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Guards;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Clocks;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Frames.Strip;
using Nagwag.Devices.Service.Tests.Health.Fakes;
using Nagwag.Devices.Service.Tests.Kept;

namespace Nagwag.Devices.Service.Tests.FastPhotos;

/// <summary>
/// What takes a watch's photos, without the loop that drives it, over the pretend camera or a test's own, on a clock
/// the test moves and in a state that allows photos.
/// </summary>
internal sealed class WatchedRig : IDisposable
{
    private readonly KeptScene _scene = new();

    /// <summary>The parts over this camera, or the pretend one, with a painter that gives a strip at once.</summary>
    public WatchedRig(IStaysOpen? camera = null, IStripPainter? painter = null)
    {
        Camera = PretendCamera.WithoutMotors(Clock);
        States = new CameraStates(Clock);
        States.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);
        States.TryChange(StateInput.PresenceSensed(isNewVisit: true), out _);

        Painter = painter ?? new StandInPainter(_ => FrameStripRig.Painted);
        Strip = new FrameStrip(Painter, taken => new($"{taken:O}", true), StripLimits.Default, TimeProvider.System,
            NullLogger<FrameStrip>.Instance);
        var warmUp = new StripWarmUp(Painter, 32, 32, TimeProvider.System, NullLogger<StripWarmUp>.Instance);
        Worker = new StripWorker(Kept.Pictures, Strip, warmUp, Signal, Clock, WorkerLog);

        var register = new HealthRegister(DeviceProfile.Camera, [], NullLogger<HealthRegister>.Instance);
        var conditions = new EyeConditions(null, register, States, CallPermissions.Camera);
        var photos = new WatchPhotos(Kept.Pictures, new WatchSenses(new WatchLease(Clock)), conditions, Worker);
        Held = new HeldPhotos(photos, Clock);
        Watched = new WatchedCamera(camera ?? Camera, LonePartCalls.Create(), Held, TimeSpan.FromSeconds(20), Clock,
            Log);
    }

    /// <summary>The clock, which stands still until a test moves it.</summary>
    public SteppedClock Clock => _scene.Clock;

    /// <summary>The queue the photos go into.</summary>
    public KeptScene Kept => _scene;

    /// <summary>The pretend camera.</summary>
    public PretendCamera Camera { get; }

    /// <summary>The Eye's state, in Detection.</summary>
    public CameraStates States { get; }

    /// <summary>What paints the strips.</summary>
    public IStripPainter Painter { get; }

    /// <summary>The one turn at a strip.</summary>
    public FrameStrip Strip { get; }

    /// <summary>The start's signal, which the worker waits for.</summary>
    public StartupSignal Signal { get; } = new();

    /// <summary>What draws the strips, not started.</summary>
    public StripWorker Worker { get; }

    /// <summary>What picks the photos that are due.</summary>
    public HeldPhotos Held { get; }

    /// <summary>The owner of the open camera.</summary>
    public WatchedCamera Watched { get; }

    /// <summary>What the owner logged.</summary>
    public RecordingLogger<WatchedCamera> Log { get; } = new();

    /// <summary>What the worker logged.</summary>
    public RecordingLogger<StripWorker> WorkerLog { get; } = new();

    /// <summary>The moment this many seconds from now.</summary>
    public SteadyMoment In(double seconds) => SteadyMoment.After(TimeSpan.FromSeconds(seconds), Clock);

    /// <summary>Moves the clock on by this many seconds.</summary>
    public void Pass(double seconds) => Clock.Advance(TimeSpan.FromSeconds(seconds));

    /// <summary>A photo taken now.</summary>
    public CameraFrame Photo() => new([1, 2, 3], Clock.GetUtcNow(), PictureReading.NotSaid);

    /// <summary>Asks for the camera for ten seconds and waits until it is open.</summary>
    public async Task OpenAsync()
    {
        Watched.Keep(In(10));
        await ControllerRig.UntilAsync(() => Camera.Openings > Camera.Closings, "the opening");
        Pass(0.5);
        await UntilNoneBecauseAsync(null);
    }

    /// <summary>Waits until the camera gives no photos for this reason, or none while it gives them.</summary>
    public Task UntilNoneBecauseAsync(GapReason? reason) =>
        ControllerRig.UntilAsync(() => Watched.WhyNone == reason, $"no photos because of {reason}");

    /// <summary>Lets it all go.</summary>
    public void Dispose()
    {
        Worker.Dispose();
        States.Dispose();
        _scene.Dispose();
    }
}
