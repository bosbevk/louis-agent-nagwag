using System.Collections.Concurrent;
using System.IO.Pipelines;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Contract.Stopping;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Children;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Fakes;
using Nagwag.Devices.Drivers.ScriptedRpicamStill;
using Nagwag.Devices.Emulators.Board;
using Nagwag.Devices.Emulators.Camera.Heat;

namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench;

/// <summary>
/// The bench's camera rig over children that are no processes, with the driver a test put on its stage, so what the rig
/// itself does is tested with no camera and with nothing started.
/// </summary>
public sealed class StagedCameraRig : BenchCameraRig
{
    /// <summary>A rig on the stage that is set now.</summary>
    public StagedCameraRig() : base(Current.MakeHardware, Current.BuildDriver, Current.Time) => Current.Rig = this;

    /// <summary>What a still's child does.</summary>
    internal enum ChildScript
    {
        /// <summary>It writes a whole still, says that the camera is cool, and ends well.</summary>
        GivesAStill,

        /// <summary>It writes nothing and runs until it is killed.</summary>
        EndsAtItsKill,

        /// <summary>It writes nothing, and a kill does nothing to it, as to a program stuck in the kernel.</summary>
        OutlivesItsKill
    }

    /// <summary>The stage of every rig built from now on. A bench case can hand nothing to the rig it builds.</summary>
    internal static Stage Current { get; set; } = new();

    /// <summary>The real rig's driver beside a pretend Pi that is cool, and a camera that is off at rest.</summary>
    internal static DriverRoles WireUpBesideAPretendPi(ICameraHardware hardware, TimeProvider time) =>
        WireUp(hardware, time, new PretendPiThermometer(), new PretendCameraPower());

    /// <summary>What stands around a rig: the real driver and a working camera, unless a test says otherwise.</summary>
    internal sealed class Stage
    {
        private int _driversBuilt;

        /// <summary>The clock the rig, its driver and its hardware are on.</summary>
        public TimeProvider Time { get; init; } = new WaitedClock();

        /// <summary>What each child does, by its place in the order they are started in, from 1.</summary>
        public Func<int, ChildScript> Script { get; set; } = _ => ChildScript.GivesAStill;

        /// <summary>How the driver is made over the rig's hardware.</summary>
        public Func<ICameraHardware, TimeProvider, DriverRoles> MakeDriver { get; init; } =
            WireUpBesideAPretendPi;

        /// <summary>Every child a rig started, in order.</summary>
        public ConcurrentQueue<ScriptedChild> Children { get; } = [];

        /// <summary>The numbers the rig built last had its hardware made with.</summary>
        public (StillSettings Stills, RpicamLimits Limits)? MadeWith { get; private set; }

        /// <summary>The hardware of the rig built last.</summary>
        public RpicamCameraHardware? Hardware { get; private set; }

        /// <summary>The rig built last.</summary>
        public StagedCameraRig? Rig { get; set; }

        /// <summary>How many drivers somebody began to build.</summary>
        public int DriversBuilt => Volatile.Read(ref _driversBuilt);

        /// <summary>The real adapter, but for the children it starts.</summary>
        internal RpicamCameraHardware MakeHardware(StillSettings stills, RpicamLimits limits, TimeProvider time)
        {
            MadeWith = (stills, limits);

            // It never looks at this machine's own list: on the Pi a real camera program could be on it.
            Hardware = new RpicamCameraHardware(stills, limits, time, _ => StartAChild(), () => null);
            return Hardware;
        }

        /// <summary>Builds the driver, and remembers that somebody tried.</summary>
        internal DriverRoles BuildDriver(ICameraHardware hardware, TimeProvider time)
        {
            Interlocked.Increment(ref _driversBuilt);
            return MakeDriver(hardware, time);
        }

        /// <summary>The next child. A camera has one still at a time, so no two are ever started at once.</summary>
        private ScriptedChild StartAChild()
        {
            var child = new ScriptedChild(Script(Children.Count + 1));
            Children.Enqueue(child);
            return child;
        }
    }

    /// <summary>A still's child that is no process, and does only what its script says.</summary>
    internal sealed class ScriptedChild : ICameraChild
    {
        private const int KilledExit = 137;

        private readonly ChildScript _script;
        private readonly Pipe _output = new();
        private readonly Pipe _errors = new();
        private readonly TaskCompletionSource<int> _exit = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>One that has just started. A still is all written by then.</summary>
        public ScriptedChild(ChildScript script)
        {
            _script = script;
            bool givesAStill = script == ChildScript.GivesAStill;
            Output = givesAStill
                ? new MemoryStream([.. ScriptedJpeg.Bytes, .. "SensorTemperature=40.000000\n"u8])
                : _output.Reader.AsStream();
            Errors = _errors.Reader.AsStream();
            if (givesAStill) End(exitCode: 0);
        }

        /// <summary>Whether somebody tried to kill it.</summary>
        public bool WasKilled { get; private set; }

        /// <summary>Whether whoever started it has let it go.</summary>
        public bool IsLetGo { get; private set; }

        /// <inheritdoc />
        public Stream Output { get; }

        /// <inheritdoc />
        public Stream Errors { get; }

        /// <inheritdoc />
        public bool HasExited => _exit.Task.IsCompleted;

        /// <inheritdoc />
        public int ExitCode => _exit.Task.Result;

        /// <inheritdoc />
        public Task WaitForExitAsync(CancellationToken cancellationToken) => _exit.Task.WaitAsync(cancellationToken);

        /// <inheritdoc />
        public void Kill()
        {
            WasKilled = true;
            if (_script != ChildScript.OutlivesItsKill) End(KilledExit);
        }

        /// <inheritdoc />
        public void Dispose() => IsLetGo = true;

        /// <summary>Closes both of its pipes and ends, as a process does.</summary>
        private void End(int exitCode)
        {
            _output.Writer.Complete();
            _errors.Writer.Complete();
            _exit.TrySetResult(exitCode);
        }
    }

    /// <summary>A driver with no hardware behind it, which keeps each answer for as long as a test holds it.</summary>
    internal sealed class ScriptedCamera : ICamera, IQualifies, IStops
    {
        /// <summary>What comes before each of its answers.</summary>
        public Func<Task> Hold { get; set; } = () => Task.CompletedTask;

        /// <summary>How it stops.</summary>
        public Func<CancellationToken, Task> Stop { get; set; } = _ => Task.CompletedTask;

        /// <inheritdoc />
        public AimAngles Aim => AnswerOnThisThread(AimAngles.Home);

        /// <inheritdoc />
        public AimReach Reach => AnswerOnThisThread(new AimReach(new AngleRange(0, 0), new AngleRange(0, 0)));

        /// <inheritdoc />
        public PictureLimits Limits => AnswerOnThisThread(PictureLimits.Provisional);

        /// <inheritdoc />
        public bool MayKeepItsModuleOpen => AnswerOnThisThread(false);

        /// <inheritdoc />
        public Task QualifyAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        /// <inheritdoc />
        public Task<CameraFrame> CaptureAsync(PictureRequest request, CancellationToken cancellationToken) =>
            AnswerAsync(new CameraFrame([0xFF], DateTimeOffset.UnixEpoch, PictureReading.NotSaid));

        /// <inheritdoc />
        public Task<SceneLight> ReadSceneLightAsync(CancellationToken cancellationToken) =>
            AnswerAsync(SceneLight.Unknown);

        /// <inheritdoc />
        public Task AimAtAsync(AimAngles aim, CancellationToken cancellationToken) => AnswerAsync(aim);

        /// <inheritdoc />
        public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
            AnswerAsync<IReadOnlyList<PartHealth>>([]);

        /// <inheritdoc />
        public Task StopAsync(CancellationToken cancellationToken) => Stop(cancellationToken);

        /// <summary>Gives this answer once it is let go.</summary>
        private async Task<T> AnswerAsync<T>(T answer)
        {
            await Hold().ConfigureAwait(false);
            return answer;
        }

        /// <summary>The same for what is no call but a value, whose reader has to stand still for it.</summary>
        private T AnswerOnThisThread<T>(T answer) => AnswerAsync(answer).GetAwaiter().GetResult();
    }
}
