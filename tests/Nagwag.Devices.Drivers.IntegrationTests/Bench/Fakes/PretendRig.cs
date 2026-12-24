using System.Collections.Concurrent;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Bounds;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Fakes;

/// <summary>
/// A bench rig with no hardware, for the pins, that does what a test wrote in its script. A type built on this one says
/// only what is different about it.
/// </summary>
public abstract class PretendRig : IBenchRig
{
    // Kept from the start, so a call that outlives its test never reaches the next test's script.
    private readonly Script _script = Current;

    /// <summary>Builds it as the script says, and the script remembers that somebody tried.</summary>
    protected PretendRig()
    {
        _script.Steps.Enqueue(Step.Built);
        _script.Build();
    }

    /// <summary>What a rig was made to do.</summary>
    public enum Step
    {
        /// <summary>Somebody began to build it.</summary>
        Built,

        /// <summary>It was asked to prove its hardware.</summary>
        Qualified,

        /// <summary>A check had it.</summary>
        Checked,

        /// <summary>It was asked to stop.</summary>
        Stopped
    }

    /// <summary>The script of every rig built from now on, since nobody can hand one to a rig as it is built.</summary>
    public static Script Current { get; set; } = new();

    /// <inheritdoc cref="IBenchRig.Part" />
    public static BenchPart Part => BenchPart.Presence;

    /// <inheritdoc cref="IBenchRig.QualifyDeadline" />
    public static TimeSpan QualifyDeadline => TimeSpan.FromSeconds(3);

    /// <inheritdoc cref="IBenchRig.WholeCheckDeadline" />
    public static TimeSpan WholeCheckDeadline => TimeSpan.FromSeconds(20);

    /// <inheritdoc cref="IBenchRig.StopDeadline" />
    public static TimeSpan StopDeadline => TimeSpan.FromSeconds(6);

    /// <inheritdoc />
    public bool HasCallsRunning => _script.HasCallsRunning();

    /// <inheritdoc cref="IBenchRig.Nodes" />
    public static IReadOnlyList<string> Nodes(string deviceRoot) => Current.Nodes(deviceRoot);

    /// <inheritdoc />
    public Task QualifyAsync(CancellationToken cancellationToken)
    {
        _script.Steps.Enqueue(Step.Qualified);
        return _script.Qualify(cancellationToken);
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        _script.Steps.Enqueue(Step.Stopped);
        return _script.Stop(cancellationToken);
    }

    /// <summary>The rig of most tests, with nothing different about it.</summary>
    public sealed class PinsRig : PretendRig;

    /// <summary>One with three other deadlines, so no two of all six are the same.</summary>
    public sealed class OtherPinsRig : PretendRig, IBenchRig
    {
        /// <inheritdoc cref="IBenchRig.QualifyDeadline" />
        public static new TimeSpan QualifyDeadline => TimeSpan.FromSeconds(7);

        /// <inheritdoc cref="IBenchRig.WholeCheckDeadline" />
        public static new TimeSpan WholeCheckDeadline => TimeSpan.FromSeconds(11);

        /// <inheritdoc cref="IBenchRig.StopDeadline" />
        public static new TimeSpan StopDeadline => TimeSpan.FromSeconds(2);
    }

    /// <summary>One of another part, the camera.</summary>
    public sealed class CameraRig : PretendRig, IBenchRig
    {
        /// <inheritdoc cref="IBenchRig.Part" />
        public static new BenchPart Part => BenchPart.Camera;
    }

    /// <summary>One whose driver gets no time to prove its hardware.</summary>
    public sealed class NoTimeRig : PretendRig, IBenchRig
    {
        /// <inheritdoc cref="IBenchRig.QualifyDeadline" />
        public static new TimeSpan QualifyDeadline => TimeSpan.Zero;
    }

    /// <summary>What a rig does at each step, and which steps came. With nothing written in it all goes well.</summary>
    public sealed class Script
    {
        /// <summary>Every step so far, of every rig with this script.</summary>
        public ConcurrentQueue<Step> Steps { get; } = [];

        /// <summary>What happens as it is built.</summary>
        public Action Build { get; set; } = () => { };

        /// <summary>How it proves its hardware.</summary>
        public Func<CancellationToken, Task> Qualify { get; set; } = _ => Task.CompletedTask;

        /// <summary>How it stops.</summary>
        public Func<CancellationToken, Task> Stop { get; set; } = _ => Task.CompletedTask;

        /// <summary>Whether a call of a check still runs.</summary>
        public Func<bool> HasCallsRunning { get; set; } = () => false;

        /// <summary>The nodes it names, below the folder they are in.</summary>
        public Func<string, IReadOnlyList<string>> Nodes { get; set; } = root => [Path.Combine(root, "gpiomem")];

        /// <summary>From now on all goes well again.</summary>
        public void DoNothingWrong()
        {
            var fresh = new Script();
            (Build, Qualify, Stop) = (fresh.Build, fresh.Qualify, fresh.Stop);
            (HasCallsRunning, Nodes) = (fresh.HasCallsRunning, fresh.Nodes);
        }
    }
}
