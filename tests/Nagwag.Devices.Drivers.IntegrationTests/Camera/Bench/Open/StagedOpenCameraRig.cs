using Nagwag.Devices.Drivers.IntegrationTests.Bench.Bounds;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Fakes;
using Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench.Open.Watching;
using Nagwag.Devices.Emulators.Board;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Camera.Heat;

namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench.Open;

/// <summary>
/// The open camera's rig over a pretend camera beside a cool pretend Pi, so what the rig and a hold do is tested with
/// nothing started.
/// </summary>
public sealed class StagedOpenCameraRig : BenchOpenCameraRig, IBenchRig
{
    /// <summary>Long enough for a test's own short hold, which no run asked for.</summary>
    public static new TimeSpan WholeCheckDeadline { get; } = TimeSpan.FromMinutes(2);

    /// <summary>A rig on the stage that is set now.</summary>
    public StagedOpenCameraRig() : base(
        new CameraParts(Current.Port, new PretendCameraHardware(), new WatchedPrograms(), [Current.Owned]),
        new PretendPiThermometer(), new PretendCameraPower(), Current.Time) => Current.Rig = this;

    /// <summary>The stage of every rig built from now on. A bench case can hand nothing to the rig it builds.</summary>
    internal static Stage Current { get; set; } = new(new WaitedClock());

    /// <summary>What stands around a rig.</summary>
    internal sealed class Stage(WaitedClock time)
    {
        /// <summary>The clock all of it is on.</summary>
        public WaitedClock Time { get; } = time;

        /// <summary>The pretend camera's port, whose pictures a test steers.</summary>
        public PretendCameraFeedPort Port { get; } = new(time);

        /// <summary>What the rig has to let go when it stops.</summary>
        public LetGo Owned { get; } = new();

        /// <summary>The rig built last.</summary>
        public StagedOpenCameraRig? Rig { get; set; }
    }

    /// <summary>Something that remembers whether it was let go.</summary>
    internal sealed class LetGo : IDisposable
    {
        /// <summary>Whether it was.</summary>
        public bool IsDone { get; private set; }

        /// <inheritdoc />
        public void Dispose() => IsDone = true;
    }
}
